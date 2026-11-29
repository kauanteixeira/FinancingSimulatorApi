using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using static ApiHelpers;

public class FabricaRateLimit : Fabrica { protected override bool LimitesAltos => false; }

public class FabricaCors : Fabrica
{
    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        base.ConfigureWebHost(b);
        b.UseSetting("Cors:Origins:0", "https://app.exemplo.com");
    }
}

public class FabricaHttps : Fabrica
{
    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        base.ConfigureWebHost(b);
        b.UseSetting("https_port", "443");
        b.UseSetting("Seguranca:RedirecionarParaHttps", "true");
    }
}

public class SegurancaTests
{
    private static object Sim() => new { valorImovel = 300000, valorEntrada = 60000, taxaJuros = 1, prazoFinanciamento = 120, tipoFinanciamento = "SAC" };

    // ---- Rate limiting
    [Fact]
    public async Task RateLimit_Login_5PorMinuto_6aTentativaRetorna429NoEnvelope()
    {
        using var f = new FabricaRateLimit();
        var c = f.CreateClient();
        for (int i = 1; i <= 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsJsonAsync("/api/Auth/login", new { email = "x@x.com", senha = "errada1" })).StatusCode);

        var r = await c.PostAsJsonAsync("/api/Auth/login", new { email = "x@x.com", senha = "errada1" });
        await AssertEnvelopeDeErro(r, 429, "muitas requisições");
        Assert.True(r.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task RateLimit_Simulacao_30PorMinuto()
    {
        using var f = new FabricaRateLimit();
        var c = f.CreateClient();
        for (int i = 1; i <= 30; i++)
            Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/Simulacao", Sim())).StatusCode);
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao", Sim()), 429);
    }

    [Fact]
    public async Task RateLimit_Geral_100PorMinuto()
    {
        using var f = new FabricaRateLimit();
        var c = f.CreateClient();
        for (int i = 1; i <= 100; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/Auth/me")).StatusCode);
        await AssertEnvelopeDeErro(await c.GetAsync("/api/Auth/me"), 429);
    }

    [Fact]
    public async Task RateLimit_AtrasDoProxy_IpsDiferentesNaoDividemACota()
    {
        using var f = new FabricaRateLimit();
        var c = f.CreateClient();
        async Task<HttpStatusCode> Login(string ip)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/Auth/login") { Content = JsonContent.Create(new { email = "x@x.com", senha = "errada1" }) };
            req.Headers.Add("X-Forwarded-For", ip);
            return (await c.SendAsync(req)).StatusCode;
        }

        for (int i = 1; i <= 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, await Login("203.0.113.1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await Login("203.0.113.1"));
        Assert.Equal(HttpStatusCode.Unauthorized, await Login("203.0.113.2"));
        // Vale a última entrada (a do Nginx): prefixar outro IP não escapa da cota.
        Assert.Equal(HttpStatusCode.TooManyRequests, await Login("198.51.100.9, 203.0.113.1"));
    }

    // ---- Saúde
    [Fact]
    public async Task Health_EmHttpDireto_Responde200_ForaDoRateLimit()
    {
        using var f = new FabricaRateLimit();
        var http = f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("http://api:8080") });
        for (int i = 1; i <= 101; i++)
            Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/health")).StatusCode);

        var r = await http.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("{\"status\":\"ok\"}", await r.Content.ReadAsStringAsync());
    }

    // ---- Corpo da requisição
    [Fact]
    public async Task CorpoGrande_Retorna413NoEnvelope()
    {
        using var f = new Fabrica();
        var corpo = new StringContent("{\"nome\":\"" + new string('a', 40 * 1024) + "\"}", Encoding.UTF8, "application/json");
        await AssertEnvelopeDeErro(await f.CreateClient().PostAsync("/api/Usuarios", corpo), 413);
    }

    // ---- CORS
    private static async Task<string?> OrigemPermitida(Fabrica f, string origem)
    {
        var req = new HttpRequestMessage(HttpMethod.Options, "/api/Simulacao");
        req.Headers.Add("Origin", origem);
        req.Headers.Add("Access-Control-Request-Method", "POST");
        req.Headers.Add("Access-Control-Request-Headers", "content-type");
        var r = await f.CreateClient().SendAsync(req);
        return r.Headers.TryGetValues("Access-Control-Allow-Origin", out var v) ? v.Single() : null;
    }

    [Fact]
    public async Task Cors_Production_SemConfiguracao_NaoLiberaNenhumaOrigem_NemLocalhost()
    {
        using var f = new Fabrica();
        Assert.Null(await OrigemPermitida(f, "http://localhost:5173"));
        Assert.Null(await OrigemPermitida(f, "https://qualquer.com"));
    }

    [Fact]
    public async Task Cors_Production_LiberaSoAsOrigensConfiguradas()
    {
        using var f = new FabricaCors();
        Assert.Equal("https://app.exemplo.com", await OrigemPermitida(f, "https://app.exemplo.com"));
        Assert.Null(await OrigemPermitida(f, "https://outro.com"));
        Assert.Null(await OrigemPermitida(f, "http://localhost:5173"));
    }

    [Fact]
    public async Task Cors_Development_LiberaLocalhost3000e5173()
    {
        using var f = new FabricaDev();
        Assert.Equal("http://localhost:5173", await OrigemPermitida(f, "http://localhost:5173"));
        Assert.Equal("http://localhost:3000", await OrigemPermitida(f, "http://localhost:3000"));
        Assert.Null(await OrigemPermitida(f, "https://outro.com"));
    }

    // ---- Cabeçalhos, HTTPS e HSTS
    [Fact]
    public async Task Cabecalhos_DeSeguranca_ESemServer()
    {
        using var f = new Fabrica();
        var r = await f.CreateClient().GetAsync("/api/Auth/me");
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", r.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", r.Headers.GetValues("Referrer-Policy").Single());
        Assert.False(r.Headers.Contains("Server"));
    }

    [Fact]
    public async Task Https_ForaDeDevelopment_RedirecionaEEnviaHsts()
    {
        using var f = new FabricaHttps();
        var http = f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("http://api.exemplo.com") });
        var redirect = await http.GetAsync("/api/Auth/me");
        Assert.Equal(HttpStatusCode.TemporaryRedirect, redirect.StatusCode);
        Assert.StartsWith("https://api.exemplo.com", redirect.Headers.Location!.ToString());

        var https = f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://api.exemplo.com") });
        var r = await https.GetAsync("/api/Auth/me");
        Assert.True(r.Headers.Contains("Strict-Transport-Security"));
    }

    [Fact]
    public async Task Https_PorPadrao_HttpDiretoSemForwardedProto_NaoRedireciona()
    {
        using var f = new Fabrica();
        var http = f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("http://api:8080") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/Auth/me")).StatusCode);
    }

    [Fact]
    public async Task Https_AtrasDoProxy_ForwardedProtoHttps_EnviaHsts()
    {
        using var f = new Fabrica();
        var http = f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("http://api.exemplo.com") });
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/Auth/me");
        req.Headers.Add("X-Forwarded-Proto", "https");
        Assert.True((await http.SendAsync(req)).Headers.Contains("Strict-Transport-Security"));
    }

    [Fact]
    public async Task Https_EmDevelopment_NaoForcaRedirecionamentoNemHsts()
    {
        using var f = new FabricaDev();
        var https = f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://api.exemplo.com") });
        Assert.False((await https.GetAsync("/api/Auth/me")).Headers.Contains("Strict-Transport-Security"));
    }
}
