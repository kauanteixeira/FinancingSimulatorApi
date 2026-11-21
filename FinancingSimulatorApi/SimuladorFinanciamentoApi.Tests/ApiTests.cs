using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SimuladorFinanciamentoApi.Data;
using Xunit;
using Xunit.Abstractions;

public class Fabrica : WebApplicationFactory<Program>
{
    private readonly string _db = Guid.NewGuid().ToString();
    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        b.UseEnvironment("Production");
        b.UseSetting("Jwt:Key", "chave-de-teste-com-mais-de-32-caracteres-123456");
        b.UseSetting("Jwt:Issuer", "teste");
        b.UseSetting("Jwt:Audience", "teste");
        b.UseSetting("ConnectionStrings:DefaultConnection", "Host=x;Database=x");
        b.ConfigureServices(s =>
        {
            var rm = s.Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)
                || (d.ServiceType.IsGenericType && d.ServiceType.GetGenericTypeDefinition().Name.StartsWith("IDbContextOptionsConfiguration"))).ToList();
            foreach (var d in rm) s.Remove(d);
            s.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_db));
        });
    }
}

public class ApiTests : IClassFixture<Fabrica>
{
    private readonly Fabrica _f; private readonly ITestOutputHelper _o;
    public ApiTests(Fabrica f, ITestOutputHelper o) { _f = f; _o = o; }

    private async Task<(int id, string token)> Cadastrar(string nome, string email, string senha = "123456")
    {
        var c = _f.CreateClient();
        var r = await c.PostAsJsonAsync("/api/Usuarios", new { nome, email, senha });
        var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        var id = j.RootElement.GetProperty("data").GetProperty("id").GetInt32();
        var l = await c.PostAsJsonAsync("/api/Auth/login", new { email, senha });
        var t = JsonDocument.Parse(await l.Content.ReadAsStringAsync()).RootElement.GetProperty("data").GetProperty("token").GetString()!;
        return (id, t);
    }
    private HttpClient Com(string token) { var c = _f.CreateClient(); c.DefaultRequestHeaders.Authorization = new("Bearer", token); return c; }

    [Fact]
    public async Task Autorizacao_UsuarioComumMexeEmOutraConta()
    {
        var a = await Cadastrar("Ana Teste", "ana@t.com");
        var b = await Cadastrar("Beto Teste", "beto@t.com");
        var ca = Com(a.token);
        var lista = await ca.GetAsync("/api/Usuarios");
        _o.WriteLine($"OBS usuario comum lista todos os usuarios: {(int)lista.StatusCode}");
        var put = await ca.PutAsJsonAsync($"/api/Usuarios/{b.id}", new { nome = "Hackeado", email = "beto@t.com" });
        _o.WriteLine($"OBS usuario A edita usuario B: {(int)put.StatusCode}");
        var del = await ca.DeleteAsync($"/api/Usuarios/{b.id}");
        _o.WriteLine($"OBS usuario A deleta usuario B: {(int)del.StatusCode}");
        var anon = await _f.CreateClient().GetAsync("/api/Usuarios");
        _o.WriteLine($"OBS anonimo lista usuarios: {(int)anon.StatusCode}");
    }

    [Fact]
    public async Task Cadastro_EmailDuplicado_E_SenhaFraca()
    {
        var c = _f.CreateClient();
        var r1 = await c.PostAsJsonAsync("/api/Usuarios", new { nome = "Dup Um", email = "dup@t.com", senha = "123456" });
        var r2 = await c.PostAsJsonAsync("/api/Usuarios", new { nome = "Dup Dois", email = "dup@t.com", senha = "123456" });
        _o.WriteLine($"OBS cadastro 1: {(int)r1.StatusCode}; mesmo e-mail de novo: {(int)r2.StatusCode}; senha '123456' aceita: {r1.IsSuccessStatusCode}");
    }

    [Fact]
    public async Task Erros_Formato_E_Vazamento()
    {
        var c = _f.CreateClient();
        var inval = await c.PostAsJsonAsync("/api/Simulacao", new { valorImovel = 0, valorEntrada = 0, taxaJuros = 1, prazoFinanciamento = 12, tipoFinanciamento = "SAC" });
        _o.WriteLine($"OBS validacao DataAnnotations: {(int)inval.StatusCode} corpo={(await inval.Content.ReadAsStringAsync())[..Math.Min(220, (await inval.Content.ReadAsStringAsync()).Length)]}");
        var regra = await c.PostAsJsonAsync("/api/Simulacao", new { valorImovel = 100000, valorEntrada = 200000, taxaJuros = 1, prazoFinanciamento = 12, tipoFinanciamento = "SAC" });
        _o.WriteLine($"OBS regra de negocio: {(int)regra.StatusCode} corpo={await regra.Content.ReadAsStringAsync()}");
        try
        {
            var enorme = await c.PostAsJsonAsync("/api/Simulacao", new { valorImovel = 79228162514264337593543950335m, valorEntrada = 0, taxaJuros = 15, prazoFinanciamento = 420, tipoFinanciamento = "PRICE" });
            _o.WriteLine($"OBS valor enorme (limite do decimal): {(int)enorme.StatusCode}");
        }
        catch (Exception e) { _o.WriteLine($"OBS valor enorme derrubou a requisicao: {e.GetType().Name}: {e.Message[..Math.Min(90, e.Message.Length)]}"); }
        var nulo = await c.PostAsJsonAsync("/api/Simulacao", new { valorImovel = 100000, valorEntrada = 1000, taxaJuros = 1, prazoFinanciamento = 12, tipoFinanciamento = "FOO" });
        _o.WriteLine($"OBS tipo invalido: {(int)nulo.StatusCode} corpo={await nulo.Content.ReadAsStringAsync()}");
    }

    [Fact]
    public async Task Simulacao_Dono_E_Swagger_E_Token()
    {
        var a = await Cadastrar("Ana Dona", "dona@t.com");
        var b = await Cadastrar("Beto Intruso", "intruso@t.com");
        var ca = Com(a.token);
        var salvar = await ca.PostAsJsonAsync("/api/Simulacao/salvar", new { valorImovel = 300000, valorEntrada = 60000, taxaJuros = 1, prazoFinanciamento = 120, tipoFinanciamento = "price" });
        var hist = JsonDocument.Parse(await ca.GetStringAsync("/api/Simulacao/historico")).RootElement.GetProperty("data");
        var simId = hist[0].GetProperty("id").GetInt32();
        var outro = await Com(b.token).GetAsync($"/api/Simulacao/{simId}");
        _o.WriteLine($"OBS salvar: {(int)salvar.StatusCode}; intruso le simulacao alheia: {(int)outro.StatusCode} (esperado 404)");
        var sw = await _f.CreateClient().GetAsync("/swagger/v1/swagger.json");
        _o.WriteLine($"OBS swagger acessivel em ambiente Production: {(int)sw.StatusCode}");
        var payload = a.token.Split('.')[1].PadRight((a.token.Split('.')[1].Length + 3) / 4 * 4, '=').Replace('-', '+').Replace('_', '/');
        _o.WriteLine($"OBS claims do token: {System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(payload))}");
        var tentativas = 0; HttpStatusCode ultimo = 0;
        for (int i = 0; i < 30; i++) { var r = await _f.CreateClient().PostAsJsonAsync("/api/Auth/login", new { email = "dona@t.com", senha = "errada1" }); ultimo = r.StatusCode; tentativas++; }
        _o.WriteLine($"OBS 30 logins errados seguidos: ultimo status {(int)ultimo} (sem bloqueio/rate limit se 401)");
    }
}
