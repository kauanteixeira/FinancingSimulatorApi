using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Configuration
{
    /// <summary>Limites de requisições por IP, por minuto. Valores padrão pedidos para o TCC; ajustáveis na seção RateLimiting.</summary>
    public sealed class RateLimitingOptions
    {
        public const string PoliticaLogin = "login";
        public const string PoliticaSimulacao = "simulacao";

        public int LoginPorJanela { get; init; } = 5;
        public int SimulacaoPorJanela { get; init; } = 30;
        public int GeralPorJanela { get; init; } = 100;
        public int JanelaSegundos { get; init; } = 60;
    }

    public static class SegurancaConfiguration
    {
        /// <summary>Tamanho máximo do corpo da requisição quando a seção Seguranca não define outro valor (as requisições reais têm poucas centenas de bytes).</summary>
        public const long TamanhoMaximoCorpoPadraoBytes = 32 * 1024;

        public static long TamanhoMaximoCorpo(IConfiguration config) =>
            config.GetValue<long?>("Seguranca:TamanhoMaximoCorpoBytes") ?? TamanhoMaximoCorpoPadraoBytes;

        /// <summary>
        /// Aceita X-Forwarded-For e X-Forwarded-Proto de qualquer origem (listas de proxies conhecidos vazias).
        /// Só é seguro porque a API é alcançável apenas pelo Nginx, na rede interna do Docker, sem porta publicada:
        /// se ela for exposta diretamente, qualquer cliente poderia falsificar o próprio IP.
        /// Com ForwardLimit = 1 (padrão) vale só a última entrada do X-Forwarded-For, que é a que o Nginx acrescenta;
        /// o que o visitante mandar no próprio cabeçalho fica à esquerda e é ignorado.
        /// </summary>
        public static IServiceCollection AddCabecalhosDeProxy(this IServiceCollection services) =>
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
            });

        public static IServiceCollection AddRateLimitingPorIp(this IServiceCollection services, IConfiguration config)
        {
            var opcoes = config.GetSection("RateLimiting").Get<RateLimitingOptions>() ?? new RateLimitingOptions();
            var janela = TimeSpan.FromSeconds(opcoes.JanelaSegundos);

            static string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";

            FixedWindowRateLimiterOptions Janela(int limite) => new()
            {
                PermitLimit = limite,
                Window = janela,
                QueueLimit = 0
            };

            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Geral: vale para todas as rotas.
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c =>
                    RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => Janela(opcoes.GeralPorJanela)));

                options.AddPolicy(RateLimitingOptions.PoliticaLogin, c =>
                    RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => Janela(opcoes.LoginPorJanela)));
                options.AddPolicy(RateLimitingOptions.PoliticaSimulacao, c =>
                    RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => Janela(opcoes.SimulacaoPorJanela)));

                options.OnRejected = async (contexto, ct) =>
                {
                    if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                        contexto.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(espera.TotalSeconds)).ToString();

                    contexto.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    await contexto.HttpContext.Response.WriteAsJsonAsync(
                        ApiResponseDto<object>.Fail("Muitas requisições. Aguarde um instante e tente novamente."), ct);
                };
            });
            return services;
        }

        /// <summary>
        /// CORS por configuração (Cors:Origins). Sem origem configurada, nenhuma origem externa é aceita.
        /// As origens de desenvolvimento (localhost:3000 e 5173) só entram em Development.
        /// </summary>
        public static IServiceCollection AddCorsPorConfiguracao(this IServiceCollection services, IConfiguration config, IHostEnvironment env)
        {
            var origens = (config.GetSection("Cors:Origins").Get<string[]>() ?? []).ToList();
            if (env.IsDevelopment())
                origens.AddRange(["http://localhost:3000", "http://localhost:5173"]);

            services.AddCors(options => options.AddPolicy("PermitirFront", policy =>
            {
                if (origens.Count > 0)
                    policy.WithOrigins(origens.Distinct().ToArray());

                policy.WithHeaders("Content-Type", "Authorization")
                      .WithMethods("GET", "POST", "PUT", "DELETE");
            }));
            return services;
        }

        public static IApplicationBuilder UseCabecalhosDeSeguranca(this IApplicationBuilder app) =>
            app.Use((contexto, next) =>
            {
                contexto.Response.OnStarting(() =>
                {
                    var h = contexto.Response.Headers;
                    h["X-Content-Type-Options"] = "nosniff";
                    h["X-Frame-Options"] = "DENY";
                    h["Referrer-Policy"] = "no-referrer";
                    return Task.CompletedTask;
                });
                return next();
            });

        /// <summary>Rejeita com 413 (no envelope) corpo declarado maior que o limite. Corpo sem Content-Length é limitado pelo Kestrel.</summary>
        public static IApplicationBuilder UseLimiteDeCorpo(this IApplicationBuilder app, long maximoBytes) =>
            app.Use(async (contexto, next) =>
            {
                if (contexto.Request.ContentLength > maximoBytes)
                {
                    contexto.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                    await contexto.Response.WriteAsJsonAsync(
                        ApiResponseDto<object>.Fail("O corpo da requisição excede o tamanho máximo permitido."));
                    return;
                }
                await next();
            });
    }
}
