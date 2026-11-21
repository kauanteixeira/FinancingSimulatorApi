using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using Xunit;
using static ApiHelpers;

public class FabricaChaveCurta : Fabrica
{
    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        base.ConfigureWebHost(b);
        b.UseSetting("Jwt:Key", "curta-demais");
    }
}

public class FabricaAdminFraco : Fabrica
{
    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        base.ConfigureWebHost(b);
        b.UseSetting("Admin:Senha", "123456");
    }
}

/// <summary>Cada teste prova uma linha da matriz de documentacao/PERMISSOES.md.</summary>
public class PermissoesTests : IClassFixture<Fabrica>
{
    private readonly Fabrica _f;
    public PermissoesTests(Fabrica f) { _f = f; }

    private static object Sim() => new { valorImovel = 300000, valorEntrada = 60000, taxaJuros = 1, prazoFinanciamento = 120, tipoFinanciamento = "PRICE" };
    private async Task<int> SalvarSimulacao(string token)
    {
        var c = _f.Com(token);
        (await c.PostAsJsonAsync("/api/Simulacao/salvar", Sim())).EnsureSuccessStatusCode();
        var hist = (await (await c.GetAsync("/api/Simulacao/historico")).LerJson()).GetProperty("data");
        return hist[0].GetProperty("id").GetInt32();
    }
    private async Task<int> IdDoAdmin(string tokenAdmin) =>
        int.Parse((await (await _f.Com(tokenAdmin).GetAsync("/api/Auth/me")).LerJson()).GetProperty("data").GetProperty("userId").GetString()!);

    // ---- Cadastro e login
    [Fact]
    public async Task Cadastro_Anonimo_Cria201_E_NuncaCriaAdmin_MesmoComRoleNoCorpo()
    {
        var email = EmailUnico("mass");
        var r = await _f.CreateClient().PostAsJsonAsync("/api/Usuarios", new { nome = "Mass Assign", email, senha = SenhaForte, role = "Admin", id = 999, perfil = "Admin" });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var d = (await r.LerJson()).GetProperty("data");
        Assert.Equal("Usuario", d.GetProperty("role").GetString());
        Assert.NotEqual(999, d.GetProperty("id").GetInt32());
        var me = (await (await _f.Com(await _f.Login(email, SenhaForte)).GetAsync("/api/Auth/me")).LerJson()).GetProperty("data");
        Assert.Equal("Usuario", me.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Me_Anonimo401_Usuario_E_Admin_VeemRole()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/Auth/me")).StatusCode);
        var u = await _f.Cadastrar();
        var meU = (await (await _f.Com(u.token).GetAsync("/api/Auth/me")).LerJson()).GetProperty("data");
        Assert.Equal("Usuario", meU.GetProperty("role").GetString());
        var meA = (await (await _f.Com(await _f.LoginAdmin()).GetAsync("/api/Auth/me")).LerJson()).GetProperty("data");
        Assert.Equal("Admin", meA.GetProperty("role").GetString());
        Assert.Equal(AdminEmail, meA.GetProperty("userEmail").GetString());
    }

    [Fact]
    public async Task Token_TemClaimDeRole()
    {
        var u = await _f.Cadastrar();
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(u.token);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Usuario");
        var admin = new JwtSecurityTokenHandler().ReadJwtToken(await _f.LoginAdmin());
        Assert.Contains(admin.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
        Assert.True(admin.ValidTo - DateTime.UtcNow <= TimeSpan.FromHours(2) + TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task TokenAntigoSemRole_NuncaVirouAdmin()
    {
        // Token válido (mesma chave), com o Id do Admin, mas sem claim de role: tratado como Usuario.
        var idAdmin = await IdDoAdmin(await _f.LoginAdmin());
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("chave-de-teste-com-mais-de-32-caracteres-123456"));
        var legado = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("teste", "teste",
            [new Claim(ClaimTypes.NameIdentifier, idAdmin.ToString()), new Claim(ClaimTypes.Name, "x"), new Claim(ClaimTypes.Email, "x@x.com")],
            expires: DateTime.UtcNow.AddHours(1), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
        await AssertEnvelopeDeErro(await _f.Com(legado).GetAsync("/api/Usuarios"), 403);
    }

    [Fact]
    public async Task ContaAntiga_ComSenhaCurta_ContinuaEntrando()
    {
        var email = EmailUnico("antigo");
        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Usuarios.Add(new Usuario { Nome = "Conta Antiga", Email = email, SenhaHash = BCrypt.Net.BCrypt.HashPassword("123456") });
            await db.SaveChangesAsync();
        }
        var r = await _f.CreateClient().PostAsJsonAsync("/api/Auth/login", new { email, senha = "123456" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }

    [Fact]
    public async Task Login_SenhaMuitoLongaOuMultibyte_Retorna401_Nunca500()
    {
        var u = await _f.Cadastrar();
        foreach (var senha in new[] { new string('é', 100), new string('x', 100) })
        {
            var r = await _f.CreateClient().PostAsJsonAsync("/api/Auth/login", new { email = u.email, senha });
            Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        }
    }

    // ---- Política de senha
    [Theory]
    [InlineData("Abcdef1!", 201)]
    [InlineData("abcdefg1!", 400)]    // sem maiúscula
    [InlineData("ABCDEFG1!", 400)]    // sem minúscula
    [InlineData("Abcdefgh!", 400)]    // sem número
    [InlineData("Abcdefg12", 400)]    // sem especial
    [InlineData("Ab1!", 400)]         // curta
    [InlineData("123456", 400)]       // a senha que antes era aceita
    public async Task PoliticaDeSenha(string senha, int esperado)
    {
        var r = await _f.CreateClient().PostAsJsonAsync("/api/Usuarios", new { nome = "Senha Teste", email = EmailUnico("pw"), senha });
        Assert.Equal(esperado, (int)r.StatusCode);
        if (esperado == 400) await AssertEnvelopeDeErro(r, 400, "senha");
    }

    [Fact]
    public async Task PoliticaDeSenha_Limite72Bytes_NoLimiteAceita_Acima_Rejeita()
    {
        var c = _f.CreateClient();
        var ok = "Aa1!" + new string('x', 68);   // 72 bytes
        Assert.Equal(HttpStatusCode.Created, (await c.PostAsJsonAsync("/api/Usuarios", new { nome = "Limite Ok", email = EmailUnico("l72"), senha = ok })).StatusCode);
        var longa = ok + "x";                      // 73 bytes
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Usuarios", new { nome = "Limite Longo", email = EmailUnico("l73"), senha = longa }), 400, "senha");
        var multibyte = "Aa1!" + new string('é', 35); // 39 caracteres, 74 bytes
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Usuarios", new { nome = "Limite Byte", email = EmailUnico("lmb"), senha = multibyte }), 400, "senha");
    }

    // ---- Simulação
    [Fact]
    public async Task Simular_Anonimo_Usuario_E_Admin_Podem()
    {
        Assert.Equal(HttpStatusCode.OK, (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao", Sim())).StatusCode);
        var u = await _f.Cadastrar();
        Assert.Equal(HttpStatusCode.OK, (await _f.Com(u.token).PostAsJsonAsync("/api/Simulacao", Sim())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _f.Com(await _f.LoginAdmin()).PostAsJsonAsync("/api/Simulacao", Sim())).StatusCode);
    }

    [Fact]
    public async Task SalvarEHistorico_Anonimo401_UsuarioSoVeAsPrprias()
    {
        var anon = _f.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/api/Simulacao/salvar", Sim())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/Simulacao/historico")).StatusCode);

        var a = await _f.Cadastrar("Ana Historico"); var b = await _f.Cadastrar("Beto Historico");
        await SalvarSimulacao(a.token);
        await SalvarSimulacao(a.token);
        await SalvarSimulacao(b.token);
        var histA = (await (await _f.Com(a.token).GetAsync("/api/Simulacao/historico")).LerJson()).GetProperty("data");
        var histB = (await (await _f.Com(b.token).GetAsync("/api/Simulacao/historico")).LerJson()).GetProperty("data");
        Assert.Equal(2, histA.GetArrayLength());
        Assert.Equal(1, histB.GetArrayLength());
        Assert.Equal(1m, histA[0].GetProperty("taxaJuros").GetDecimal());
    }

    [Fact]
    public async Task DetalheDeSimulacao_Anonimo401_Dono200_Outro404_Admin200()
    {
        var a = await _f.Cadastrar("Ana Dona"); var b = await _f.Cadastrar("Beto Intruso");
        var simId = await SalvarSimulacao(a.token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync($"/api/Simulacao/{simId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _f.Com(a.token).GetAsync($"/api/Simulacao/{simId}")).StatusCode);
        await AssertEnvelopeDeErro(await _f.Com(b.token).GetAsync($"/api/Simulacao/{simId}"), 404);
        Assert.Equal(HttpStatusCode.OK, (await _f.Com(await _f.LoginAdmin()).GetAsync($"/api/Simulacao/{simId}")).StatusCode);
    }

    [Fact]
    public async Task TodasAsSimulacoes_Anonimo401_Usuario403_Admin200()
    {
        var a = await _f.Cadastrar("Ana Todas");
        await SalvarSimulacao(a.token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/Simulacao/todas")).StatusCode);
        await AssertEnvelopeDeErro(await _f.Com(a.token).GetAsync("/api/Simulacao/todas"), 403);
        var admin = await _f.Com(await _f.LoginAdmin()).GetAsync("/api/Simulacao/todas");
        Assert.Equal(HttpStatusCode.OK, admin.StatusCode);
        var dados = (await admin.LerJson()).GetProperty("data");
        Assert.True(dados.GetArrayLength() >= 1);
        Assert.True(dados[0].TryGetProperty("usuarioId", out _));
    }

    // ---- Usuários
    [Fact]
    public async Task ListarUsuarios_Anonimo401_Usuario403_Admin200()
    {
        var u = await _f.Cadastrar();
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/Usuarios")).StatusCode);
        await AssertEnvelopeDeErro(await _f.Com(u.token).GetAsync("/api/Usuarios"), 403);
        var r = await _f.Com(await _f.LoginAdmin()).GetAsync("/api/Usuarios");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var lista = (await r.LerJson()).GetProperty("data");
        Assert.Contains(lista.EnumerateArray(), x => x.GetProperty("email").GetString() == u.email);
        Assert.DoesNotContain("senhaHash", (await r.Content.ReadAsStringAsync()), StringComparison.OrdinalIgnoreCase); // nunca expõe hash
    }

    [Fact]
    public async Task ObterUsuario_Anonimo401_ProprioOk_OutroForbidden_AdminQualquer()
    {
        var a = await _f.Cadastrar("Ana Obter"); var b = await _f.Cadastrar("Beto Obter");
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync($"/api/Usuarios/{a.id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _f.Com(a.token).GetAsync($"/api/Usuarios/{a.id}")).StatusCode);
        await AssertEnvelopeDeErro(await _f.Com(a.token).GetAsync($"/api/Usuarios/{b.id}"), 403);
        await AssertEnvelopeDeErro(await _f.Com(a.token).GetAsync("/api/Usuarios/99999999"), 403); // não revela se o Id existe
        var admin = _f.Com(await _f.LoginAdmin());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/Usuarios/{b.id}")).StatusCode);
        await AssertEnvelopeDeErro(await admin.GetAsync("/api/Usuarios/99999999"), 404);
    }

    [Fact]
    public async Task AtualizarUsuario_Anonimo401_ProprioOk_OutroForbidden_AdminQualquer()
    {
        var a = await _f.Cadastrar("Ana Put"); var b = await _f.Cadastrar("Beto Put");
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().PutAsJsonAsync($"/api/Usuarios/{a.id}", new { nome = "Qualquer", email = a.email })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _f.Com(a.token).PutAsJsonAsync($"/api/Usuarios/{a.id}", new { nome = "Ana Nova", email = a.email })).StatusCode);
        await AssertEnvelopeDeErro(await _f.Com(a.token).PutAsJsonAsync($"/api/Usuarios/{b.id}", new { nome = "Hackeado", email = b.email }), 403);
        var depois = (await (await _f.Com(b.token).GetAsync($"/api/Usuarios/{b.id}")).LerJson()).GetProperty("data");
        Assert.Equal("Beto Put", depois.GetProperty("nome").GetString());   // B não foi alterado
        Assert.Equal(HttpStatusCode.OK, (await _f.Com(await _f.LoginAdmin()).PutAsJsonAsync($"/api/Usuarios/{b.id}", new { nome = "Beto Pelo Admin", email = b.email })).StatusCode);
    }

    [Fact]
    public async Task Usuario_NaoAlteraOProprioRole()
    {
        var a = await _f.Cadastrar("Ana Role");
        var r = await _f.Com(a.token).PutAsJsonAsync($"/api/Usuarios/{a.id}", new { nome = "Ana Role", email = a.email, role = "Admin", perfil = "Admin" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("Usuario", (await r.LerJson()).GetProperty("data").GetProperty("role").GetString());
        var novoToken = await _f.Login(a.email, SenhaForte);
        Assert.Equal("Usuario", (await (await _f.Com(novoToken).GetAsync("/api/Auth/me")).LerJson()).GetProperty("data").GetProperty("role").GetString());
        await AssertEnvelopeDeErro(await _f.Com(novoToken).GetAsync("/api/Usuarios"), 403);
    }

    [Fact]
    public async Task DeletarUsuario_Anonimo401_Usuario403_Admin200_UltimoAdminProtegido()
    {
        var a = await _f.Cadastrar("Ana Del"); var b = await _f.Cadastrar("Beto Del");
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().DeleteAsync($"/api/Usuarios/{b.id}")).StatusCode);
        await AssertEnvelopeDeErro(await _f.Com(a.token).DeleteAsync($"/api/Usuarios/{b.id}"), 403);   // outro
        await AssertEnvelopeDeErro(await _f.Com(a.token).DeleteAsync($"/api/Usuarios/{a.id}"), 403);   // nem a própria conta
        Assert.Equal(HttpStatusCode.OK, (await _f.Com(b.token).GetAsync($"/api/Usuarios/{b.id}")).StatusCode); // B continua existindo

        var tokenAdmin = await _f.LoginAdmin();
        var admin = _f.Com(tokenAdmin);
        Assert.Equal(HttpStatusCode.OK, (await admin.DeleteAsync($"/api/Usuarios/{b.id}")).StatusCode);
        await AssertEnvelopeDeErro(await admin.GetAsync($"/api/Usuarios/{b.id}"), 404);
        await AssertEnvelopeDeErro(await admin.DeleteAsync("/api/Usuarios/99999999"), 404);

        // O único Admin não pode remover a si mesmo.
        await AssertEnvelopeDeErro(await admin.DeleteAsync($"/api/Usuarios/{await IdDoAdmin(tokenAdmin)}"), 400, "último administrador");
    }

    // ---- Configuração segura
    [Fact]
    public void Jwt_ChaveCurta_FalhaNaInicializacao()
    {
        using var f = new FabricaChaveCurta();
        var ex = Assert.ThrowsAny<Exception>(() => f.CreateClient());
        Assert.Contains("Jwt:Key", ex.ToString());
    }

    [Fact]
    public async Task AdminInicial_ComSenhaFraca_NaoEhCriado()
    {
        using var f = new FabricaAdminFraco();
        var r = await f.CreateClient().PostAsJsonAsync("/api/Auth/login", new { email = AdminEmail, senha = "123456" });
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }
}
