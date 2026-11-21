using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

/// <summary>
/// Observações de comportamento atual que viram Assert nas Fases 6 (permissões) e 7 (rate limit, cabeçalhos).
/// </summary>
public class ApiTests : IClassFixture<Fabrica>
{
    private readonly Fabrica _f; private readonly ITestOutputHelper _o;
    public ApiTests(Fabrica f, ITestOutputHelper o) { _f = f; _o = o; }

    [Fact]
    public async Task Autorizacao_UsuarioComumMexeEmOutraConta()
    {
        var a = await _f.Cadastrar("Ana Teste");
        var b = await _f.Cadastrar("Beto Teste");
        var ca = _f.Com(a.token);
        var lista = await ca.GetAsync("/api/Usuarios");
        _o.WriteLine($"OBS usuario comum lista todos os usuarios: {(int)lista.StatusCode}");
        var put = await ca.PutAsJsonAsync($"/api/Usuarios/{b.id}", new { nome = "Hackeado", email = b.email });
        _o.WriteLine($"OBS usuario A edita usuario B: {(int)put.StatusCode}");
        var del = await ca.DeleteAsync($"/api/Usuarios/{b.id}");
        _o.WriteLine($"OBS usuario A deleta usuario B: {(int)del.StatusCode}");
        var anon = await _f.CreateClient().GetAsync("/api/Usuarios");
        _o.WriteLine($"OBS anonimo lista usuarios: {(int)anon.StatusCode}");
    }

    [Fact]
    public async Task Simulacao_Dono_Token_E_RateLimit()
    {
        var a = await _f.Cadastrar("Ana Dona");
        var b = await _f.Cadastrar("Beto Intruso");
        var ca = _f.Com(a.token);
        var salvar = await ca.PostAsJsonAsync("/api/Simulacao/salvar", new { valorImovel = 300000, valorEntrada = 60000, taxaJuros = 1, prazoFinanciamento = 120, tipoFinanciamento = "price" });
        var hist = JsonDocument.Parse(await ca.GetStringAsync("/api/Simulacao/historico")).RootElement.GetProperty("data");
        var simId = hist[0].GetProperty("id").GetInt32();
        var outro = await _f.Com(b.token).GetAsync($"/api/Simulacao/{simId}");
        _o.WriteLine($"OBS salvar: {(int)salvar.StatusCode}; intruso le simulacao alheia: {(int)outro.StatusCode} (esperado 404)");
        var payload = a.token.Split('.')[1].PadRight((a.token.Split('.')[1].Length + 3) / 4 * 4, '=').Replace('-', '+').Replace('_', '/');
        _o.WriteLine($"OBS claims do token: {System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(payload))}");
        HttpStatusCode ultimo = 0;
        for (int i = 0; i < 30; i++) { var r = await _f.CreateClient().PostAsJsonAsync("/api/Auth/login", new { email = a.email, senha = "errada1" }); ultimo = r.StatusCode; }
        _o.WriteLine($"OBS 30 logins errados seguidos: ultimo status {(int)ultimo} (sem bloqueio/rate limit se 401)");
    }
}
