using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Configuration;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

var tamanhoMaximoCorpo = SegurancaConfiguration.TamanhoMaximoCorpo(builder.Configuration);
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = tamanhoMaximoCorpo;
});

builder.Services.AddControllers();
builder.Services.AddRespostaDeValidacaoPadrao();
builder.Services.AddServicosDaAplicacao(builder.Configuration);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSwaggerComJwt();
builder.Services.AddAutenticacaoJwt(builder.Configuration);
builder.Services.AddCorsPorConfiguracao(builder.Configuration, builder.Environment);
builder.Services.AddRateLimitingPorIp(builder.Configuration);
builder.Services.AddCabecalhosDeProxy();

var app = builder.Build();

// Antes de tudo: troca o IP e o esquema da conexão pelos que o Nginx informou,
// para que o rate limit por IP e o HTTPS enxerguem o visitante, e não o proxy.
app.UseForwardedHeaders();
// Em seguida: captura qualquer exceção dos middlewares seguintes e devolve o envelope.
app.UseMiddleware<TratamentoExcecoesMiddleware>();
app.UseCabecalhosDeSeguranca();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    // Em produção o Nginx já redireciona HTTP para HTTPS e a API não tem porta publicada.
    // Redirecionar aqui faria o healthcheck interno do Docker (HTTP direto, sem X-Forwarded-Proto) receber 307.
    if (builder.Configuration.GetValue<bool>("Seguranca:RedirecionarParaHttps"))
        app.UseHttpsRedirection();
}

app.UseLimiteDeCorpo(tamanhoMaximoCorpo);
app.UseCors("PermitirFront");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Swagger só em desenvolvimento.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

// Healthcheck do Docker e do Nginx: não consulta o banco, não expõe dados e fica fora do rate limit.
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous().DisableRateLimiting();

await app.AplicarMigrationsAsync();
await app.CriarAdminInicialAsync();

app.Run();

public partial class Program { }
