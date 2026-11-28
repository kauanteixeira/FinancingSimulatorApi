using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SimuladorFinanciamentoApi.Configuration;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using Xunit;

public class AdminInicialTests
{
    private static (ServiceProvider sp, IConfiguration cfg) Montar(string? email, string? senha)
    {
        var dados = new Dictionary<string, string?> { ["Admin:Email"] = email, ["Admin:Senha"] = senha };
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(dados).Build();
        var banco = Guid.NewGuid().ToString(); // mesmo banco em todos os escopos
        var sp = new ServiceCollection().AddLogging()
            .AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(banco)).BuildServiceProvider();
        return (sp, cfg);
    }

    private static List<Usuario> Todos(ServiceProvider sp) => sp.CreateScope().ServiceProvider.GetRequiredService<AppDbContext>().Usuarios.AsNoTracking().ToList();

    [Fact]
    public async Task SemConfiguracao_NaoCriaAdmin()
    {
        var (sp, cfg) = Montar(null, null);
        await AdminInicial.CriarAdminInicialAsync(sp, cfg);
        Assert.Empty(Todos(sp));
    }

    [Fact]
    public async Task ComConfiguracaoValida_CriaUmAdmin_ENaoDuplicaNoSegundoBoot()
    {
        var (sp, cfg) = Montar("Chefe@Teste.com", "Admin@12345");
        await AdminInicial.CriarAdminInicialAsync(sp, cfg);
        await AdminInicial.CriarAdminInicialAsync(sp, cfg);
        var admin = Assert.Single(Todos(sp));
        Assert.Equal(Perfis.Admin, admin.Role);
        Assert.Equal("chefe@teste.com", admin.Email);
        Assert.True(BCrypt.Net.BCrypt.Verify("Admin@12345", admin.SenhaHash));
    }

    [Fact]
    public async Task ContaExistenteComOEmailDoAdmin_NaoEhPromovida()
    {
        // Cenário de pré-sequestro: alguém cadastrou o e-mail do Admin antes do primeiro boot.
        var (sp, cfg) = Montar("admin@teste.com", "Admin@12345");
        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Usuarios.Add(new Usuario { Nome = "Intruso", Email = "admin@teste.com", SenhaHash = BCrypt.Net.BCrypt.HashPassword("Outra@1234") });
            await db.SaveChangesAsync();
        }
        await AdminInicial.CriarAdminInicialAsync(sp, cfg);
        var u = Assert.Single(Todos(sp));
        Assert.Equal(Perfis.Usuario, u.Role);
    }
}

public class FabricaComMigrations : Fabrica
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder b)
    {
        base.ConfigureWebHost(b);
        b.UseSetting("Banco:AplicarMigrationsNaInicializacao", "true");
    }
}

public class MigracoesNaInicializacaoTests
{
    [Fact]
    public async Task ComFlagLigada_EmBancoInMemory_IgnoraMigrations_ESobeComAdmin()
    {
        using var f = new FabricaComMigrations();
        Assert.False(string.IsNullOrEmpty(await f.LoginAdmin()));
    }
}
