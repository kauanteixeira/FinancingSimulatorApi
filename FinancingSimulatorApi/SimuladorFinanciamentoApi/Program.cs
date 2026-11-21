using SimuladorFinanciamentoApi.Configuration;
using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Data;

var builder = WebApplication.CreateBuilder(args);

// Adiciona suporte a Controllers
builder.Services.AddControllers();

// Dependency Injection
builder.Services.AddServicosDaAplicacao();

//DbContext
builder.Services.AddDbContext<AppDbContext> (options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

// Configuração do Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configuração do JWT
builder.Services.AddAutenticacaoJwt(builder.Configuration);

// Configuração do CORS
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

// HTTPS
app.UseHttpsRedirection();

// Habilita CORS
app.UseCors("PermitirFront");

// Middleware de autenticação
app.UseAuthentication();
app.UseAuthorization();

// Habilita Swagger
app.UseSwagger();
app.UseSwaggerUI();

// Mapeia os controllers
app.MapControllers();

app.Run();

public partial class Program { }
