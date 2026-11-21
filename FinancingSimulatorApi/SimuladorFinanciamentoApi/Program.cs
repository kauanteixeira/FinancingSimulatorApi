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

var app = builder.Build();

// Primeiro: captura qualquer exceção dos middlewares seguintes e devolve o envelope.
app.UseMiddleware<TratamentoExcecoesMiddleware>();
app.UseCabecalhosDeSeguranca();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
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

await app.CriarAdminInicialAsync();

app.Run();

public partial class Program { }
