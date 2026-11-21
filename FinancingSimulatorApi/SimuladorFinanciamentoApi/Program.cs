using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Configuration;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddRespostaDeValidacaoPadrao();
builder.Services.AddServicosDaAplicacao();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSwaggerComJwt();
builder.Services.AddAutenticacaoJwt(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirFront", policy =>
    {
        policy.WithOrigins(
                "http://localhost:3000",
                "http://localhost:5173"
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// Primeiro: captura qualquer exceção dos middlewares seguintes e devolve o envelope.
app.UseMiddleware<TratamentoExcecoesMiddleware>();

app.UseHttpsRedirection();
app.UseCors("PermitirFront");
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
