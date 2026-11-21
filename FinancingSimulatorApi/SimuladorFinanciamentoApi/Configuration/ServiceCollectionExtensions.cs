using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using SimuladorFinanciamentoApi.Domain.Calculo;
using SimuladorFinanciamentoApi.Services;

namespace SimuladorFinanciamentoApi.Configuration
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddServicosDaAplicacao(this IServiceCollection services)
        {
            services.AddSingleton<ISistemaAmortizacao, SacCalculator>();
            services.AddSingleton<ISistemaAmortizacao, PriceCalculator>();

            services.AddScoped<ISimuladorService, SimuladorService>();
            services.AddScoped<ISimulacaoService, SimulacaoService>();
            services.AddScoped<IUsuarioService, UsuarioService>();
            services.AddScoped<ILoginService, LoginService>();
            services.AddScoped<ITokenService, TokenService>();
            return services;
        }

        public static IServiceCollection AddAutenticacaoJwt(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,

                        ValidIssuer = configuration["Jwt:Issuer"],
                        ValidAudience = configuration["Jwt:Audience"],

                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!))
                    };
                });

            services.AddAuthorization();
            return services;
        }
    }
}
