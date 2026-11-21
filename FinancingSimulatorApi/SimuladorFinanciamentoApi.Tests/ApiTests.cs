using System.Net;
using System.Net.Http.Json;
using Xunit;
using Xunit.Abstractions;

/// <summary>Observação de comportamento atual que vira Assert na Fase 7 (rate limiting).</summary>
public class ApiTests : IClassFixture<Fabrica>
{
    private readonly Fabrica _f; private readonly ITestOutputHelper _o;
    public ApiTests(Fabrica f, ITestOutputHelper o) { _f = f; _o = o; }

    [Fact]
    public async Task RateLimit_LoginErrado()
    {
        var a = await _f.Cadastrar("Ana RateLimit");
        HttpStatusCode ultimo = 0;
        for (int i = 0; i < 30; i++) { var r = await _f.CreateClient().PostAsJsonAsync("/api/Auth/login", new { email = a.email, senha = "errada1" }); ultimo = r.StatusCode; }
        _o.WriteLine($"OBS 30 logins errados seguidos: ultimo status {(int)ultimo} (sem bloqueio/rate limit se 401)");
    }
}
