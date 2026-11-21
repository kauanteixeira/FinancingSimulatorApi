using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Calculo;
using SimuladorFinanciamentoApi.Domain.Custos;
using SimuladorFinanciamentoApi.Domain.Perfil;
using SimuladorFinanciamentoApi.Middleware;
using SimuladorFinanciamentoApi.Services;

namespace SimuladorFinanciamentoApi.Configuration
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddServicosDaAplicacao(this IServiceCollection services, IConfiguration configuration)
        {
            var perfil = configuration.GetSection("PerfilFinanceiro").Get<ConfiguracaoPerfilFinanceiro>() ?? new ConfiguracaoPerfilFinanceiro();
            perfil.Validar(); // falha na inicialização se a configuração for inconsistente
            services.AddSingleton(perfil);

            var limites = configuration.GetSection("LimitesSimulacao").Get<LimitesSimulacaoConfig>() ?? new LimitesSimulacaoConfig();
            limites.Validar();
            services.AddSingleton(limites);

            var referencias = configuration.GetSection("ReferenciasDidaticas").Get<ReferenciasDidaticas>() ?? new ReferenciasDidaticas();
            referencias.Validar();
            services.AddSingleton(referencias);
            services.AddSingleton<ICalculadoraCustos, CalculadoraCustos>();
            services.AddSingleton<ICalculadoraAmortizacaoExtra, CalculadoraAmortizacaoExtra>();
            services.AddSingleton<IAvaliadorPerfil, AvaliadorPerfil>();
            services.AddScoped<IPerfilFinanceiroService, PerfilFinanceiroService>();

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
            var jwt = JwtOptions.Carregar(configuration);
            services.AddSingleton(jwt);

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ClockSkew = JwtOptions.ToleranciaDeRelogio,

                        ValidIssuer = jwt.Issuer,
                        ValidAudience = jwt.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
                    };
                });

            services.AddAuthorizationBuilder()
                .AddPolicy(Politicas.SomenteAdmin, policy => policy.RequireRole(Perfis.Admin));
            services.AddSingleton<IAuthorizationMiddlewareResultHandler, RespostaDeAutorizacaoHandler>();
            return services;
        }
    }
}
