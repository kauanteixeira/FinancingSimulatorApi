using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SimuladorFinanciamentoApi.Data;

/// <summary>API em memória (banco InMemory). Ambiente Production por padrão, como em produção.</summary>
public class Fabrica : WebApplicationFactory<Program>
{
    private readonly string _db = Guid.NewGuid().ToString();
    protected virtual string Ambiente => "Production";
    protected virtual bool LimitesAltos => true;
    protected virtual void AjustarServicos(IServiceCollection services) { }

    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        b.UseEnvironment(Ambiente);
        b.UseSetting("Jwt:Key", "chave-de-teste-com-mais-de-32-caracteres-123456");
        b.UseSetting("Jwt:Issuer", "teste");
        b.UseSetting("Jwt:Audience", "teste");
        b.UseSetting("ConnectionStrings:DefaultConnection", "Host=x;Database=x");
        // Rate limiting alto nos testes gerais (os testes de limite usam FabricaRateLimit, com os valores padrão).
        if (LimitesAltos)
            foreach (var chave in new[] { "LoginPorJanela", "SimulacaoPorJanela", "GeralPorJanela" })
                b.UseSetting($"RateLimiting:{chave}", "100000");
        b.UseSetting("Admin:Email", ApiHelpers.AdminEmail);
        b.UseSetting("Admin:Senha", ApiHelpers.AdminSenha);
        b.ConfigureServices(s =>
        {
            var rm = s.Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)
                || (d.ServiceType.IsGenericType && d.ServiceType.GetGenericTypeDefinition().Name.StartsWith("IDbContextOptionsConfiguration"))).ToList();
            foreach (var d in rm) s.Remove(d);
            s.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_db));
            AjustarServicos(s);
        });
    }
}

public static class ApiHelpers
{
    public const string SenhaForte = "Senha@123";
    public const string AdminEmail = "admin@teste.com";
    public const string AdminSenha = "Admin@12345";

    public static Task<string> LoginAdmin(this Fabrica f) => f.Login(AdminEmail, AdminSenha);

    public static string EmailUnico(string prefixo = "u") => $"{prefixo}{Guid.NewGuid():N}@teste.com";

    public static async Task<JsonElement> LerJson(this HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.Clone();

    public static async Task<(int id, string email, string token)> Cadastrar(this Fabrica f, string nome = "Pessoa Teste", string? email = null, string senha = SenhaForte)
    {
        email ??= EmailUnico();
        var c = f.CreateClient();
        var r = await c.PostAsJsonAsync("/api/Usuarios", new { nome, email, senha });
        r.EnsureSuccessStatusCode();
        var id = (await r.LerJson()).GetProperty("data").GetProperty("id").GetInt32();
        return (id, email, await f.Login(email, senha));
    }

    public static async Task<string> Login(this Fabrica f, string email, string senha)
    {
        var l = await f.CreateClient().PostAsJsonAsync("/api/Auth/login", new { email, senha });
        l.EnsureSuccessStatusCode();
        return (await l.LerJson()).GetProperty("data").GetProperty("token").GetString()!;
    }

    public static HttpClient Com(this Fabrica f, string token)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return c;
    }

    /// <summary>Todo erro deve vir no envelope { success:false, message, data:null }.</summary>
    public static async Task AssertEnvelopeDeErro(HttpResponseMessage r, int statusEsperado, string? trechoDaMensagem = null)
    {
        Xunit.Assert.Equal(statusEsperado, (int)r.StatusCode);
        var j = await r.LerJson();
        Xunit.Assert.False(j.GetProperty("success").GetBoolean());
        var msg = j.GetProperty("message").GetString();
        Xunit.Assert.False(string.IsNullOrWhiteSpace(msg));
        Xunit.Assert.Equal(JsonValueKind.Null, j.GetProperty("data").ValueKind);
        if (trechoDaMensagem != null) Xunit.Assert.Contains(trechoDaMensagem, msg, StringComparison.OrdinalIgnoreCase);
    }
}
