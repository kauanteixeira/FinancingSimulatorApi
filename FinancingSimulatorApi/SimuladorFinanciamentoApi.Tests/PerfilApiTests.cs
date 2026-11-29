using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Perfil;
using Xunit;
using static ApiHelpers;

/// <summary>Captura todo log de nível Trace para cima, para provar que dado de perfil nunca é registrado.</summary>
public sealed class CapturaDeLogs : ILoggerProvider
{
    public ConcurrentQueue<string> Linhas { get; } = new();
    public ILogger CreateLogger(string categoria) => new Logger(this, categoria);
    public void Dispose() { }

    private sealed class Logger(CapturaDeLogs pai, string categoria) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel nivel, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> formatador)
        {
            var texto = $"{categoria}: {formatador(state, ex)}";
            if (state is IEnumerable<KeyValuePair<string, object?>> pares)
                texto += " | " + string.Join(", ", pares.Select(p => $"{p.Key}={p.Value}"));
            if (ex != null) texto += " | " + ex;
            pai.Linhas.Enqueue(texto);
        }
    }
}

public class FabricaComLogs : Fabrica
{
    public CapturaDeLogs Logs { get; } = new();
    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        base.ConfigureWebHost(b);
        b.UseSetting("Logging:LogLevel:Default", "Trace");
        b.ConfigureLogging(l => { l.SetMinimumLevel(LogLevel.Trace); l.AddProvider(Logs); });
    }
}

public class FabricaPerfilComFalha : FabricaComLogs
{
    protected override void AjustarServicos(IServiceCollection s) => s.AddSingleton<IAvaliadorPerfil, AvaliadorQueFalha>();
    private class AvaliadorQueFalha : IAvaliadorPerfil
    {
        public AnalisePerfil Avaliar(DadosPerfil dados) => throw new InvalidOperationException("falha simulada");
    }
}

public class PerfilApiTests : IClassFixture<Fabrica>, IClassFixture<FabricaComLogs>, IClassFixture<FabricaPerfilComFalha>
{
    private readonly Fabrica _f; private readonly FabricaComLogs _logs; private readonly FabricaPerfilComFalha _falha;
    public PerfilApiTests(Fabrica f, FabricaComLogs logs, FabricaPerfilComFalha falha) { _f = f; _logs = logs; _falha = falha; }

    private static Dictionary<string, object?> Perfil(Action<Dictionary<string, object?>>? ajusta = null)
    {
        var p = new Dictionary<string, object?>
        {
            ["rendaBruta"] = 8000, ["rendaLiquida"] = 7000, ["despesasFixas"] = 2400, ["parcelasDividas"] = 0,
            ["tempoServicoMeses"] = 30, ["tempoRegistroMeses"] = 60
        };
        ajusta?.Invoke(p);
        return p;
    }

    private static Dictionary<string, object?> ComObjetivo(decimal imovel, decimal entrada, decimal taxa, int prazo) =>
        Perfil(p => p["objetivo"] = new { valorImovel = imovel, valorEntrada = entrada, taxaJuros = taxa, prazoMeses = prazo });

    // ---- Autenticação

    [Fact]
    public async Task SemToken_Retorna401SemCorpo_NasQuatroRotas()
    {
        var c = _f.CreateClient();
        foreach (var r in new[]
        {
            await c.PostAsJsonAsync("/api/Perfil/analisar", Perfil()), await c.GetAsync("/api/Perfil"),
            await c.PutAsJsonAsync("/api/Perfil", Perfil()), await c.DeleteAsync("/api/Perfil")
        })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
            Assert.Equal("", await r.Content.ReadAsStringAsync());
        }
    }

    // ---- Analisar (sem salvar)

    [Fact]
    public async Task Analisar_DevolveAnaliseCompleta_ENaoSalvaNada()
    {
        var u = await _f.Cadastrar();
        var c = _f.Com(u.token);
        var r = await c.PostAsJsonAsync("/api/Perfil/analisar", ComObjetivo(320000, 100000, 1, 240));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var d = (await r.LerJson()).GetProperty("data");
        foreach (var campo in new[] { "rendaBrutaTotal", "rendaLiquidaTotal", "rendaLivre", "limiteBanco", "limiteSaudavel", "parcelaMaximaRecomendada",
                     "score", "semaforo", "componentes", "pontosFortes", "pontosAtencao", "aviso", "recomendacao", "planoAjuste" })
            Assert.True(d.TryGetProperty(campo, out _), campo);
        Assert.Equal(2300m, d.GetProperty("parcelaMaximaRecomendada").GetDecimal());
        Assert.Equal(4, d.GetProperty("componentes").GetArrayLength());
        Assert.Equal("Nenhum", d.GetProperty("recomendacao").GetProperty("sistema").GetString());
        Assert.Equal("Price", d.GetProperty("planoAjuste").GetProperty("sistemaReferencia").GetString());
        // não salvou
        await AssertEnvelopeDeErro(await c.GetAsync("/api/Perfil"), 404);
    }

    [Fact]
    public async Task Analisar_SemObjetivo_RecomendacaoEPlanoNulos()
    {
        var d = (await (await _f.Com((await _f.Cadastrar()).token).PostAsJsonAsync("/api/Perfil/analisar", Perfil())).LerJson()).GetProperty("data");
        Assert.Equal(System.Text.Json.JsonValueKind.Null, d.GetProperty("recomendacao").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, d.GetProperty("planoAjuste").ValueKind);
    }

    // ---- Salvar, editar e apagar

    [Fact]
    public async Task Put_Cria_Edita_Get_Delete()
    {
        var c = _f.Com((await _f.Cadastrar()).token);
        await AssertEnvelopeDeErro(await c.GetAsync("/api/Perfil"), 404, "ainda não salvou");

        var criado = await c.PutAsJsonAsync("/api/Perfil", Perfil(p => { p["rendaAdicional"] = 1500; p["reservaFinanceira"] = 20000; }));
        Assert.Equal(HttpStatusCode.OK, criado.StatusCode);
        var g1 = (await (await c.GetAsync("/api/Perfil")).LerJson()).GetProperty("data");
        Assert.Equal(8000m, g1.GetProperty("rendaBruta").GetDecimal());
        Assert.Equal(1500m, g1.GetProperty("rendaAdicional").GetDecimal());
        Assert.Equal(20000m, g1.GetProperty("reservaFinanceira").GetDecimal());

        // editar: upsert, continua sendo um só
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsJsonAsync("/api/Perfil", ComObjetivo(300000, 60000, 1, 120))).StatusCode);
        var g2 = (await (await c.GetAsync("/api/Perfil")).LerJson()).GetProperty("data");
        Assert.Equal(0m, g2.GetProperty("rendaAdicional").GetDecimal());       // campo ausente volta ao padrão 0
        Assert.Equal(300000m, g2.GetProperty("objetivo").GetProperty("valorImovel").GetDecimal());
        Assert.Equal(120, g2.GetProperty("objetivo").GetProperty("prazoMeses").GetInt32());

        using (var scope = _f.Services.CreateScope())
            Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<AppDbContext>().PerfisFinanceiros.CountAsync(p => p.RendaBruta == 8000m && p.ObjetivoValorImovel == 300000m));

        Assert.Equal(HttpStatusCode.OK, (await c.DeleteAsync("/api/Perfil")).StatusCode);
        await AssertEnvelopeDeErro(await c.GetAsync("/api/Perfil"), 404);
        await AssertEnvelopeDeErro(await c.DeleteAsync("/api/Perfil"), 404);
    }

    // ---- Isolamento entre usuários

    [Fact]
    public async Task UsuarioB_NaoVeNemAlteraNemApagaOPerfilDoUsuarioA()
    {
        var a = await _f.Cadastrar("Ana Perfil"); var b = await _f.Cadastrar("Beto Perfil");
        var ca = _f.Com(a.token); var cb = _f.Com(b.token);
        await ca.PutAsJsonAsync("/api/Perfil", Perfil(p => p["rendaBruta"] = 12345));

        await AssertEnvelopeDeErro(await cb.GetAsync("/api/Perfil"), 404);
        await AssertEnvelopeDeErro(await cb.DeleteAsync("/api/Perfil"), 404);
        await cb.PutAsJsonAsync("/api/Perfil", Perfil(p => p["rendaBruta"] = 999));

        var doA = (await (await ca.GetAsync("/api/Perfil")).LerJson()).GetProperty("data");
        Assert.Equal(12345m, doA.GetProperty("rendaBruta").GetDecimal());
        var doB = (await (await cb.GetAsync("/api/Perfil")).LerJson()).GetProperty("data");
        Assert.Equal(999m, doB.GetProperty("rendaBruta").GetDecimal());
    }

    [Fact]
    public async Task Admin_TemSoOProprioPerfil_NaoHaRotaParaOPerfilDeOutros()
    {
        var a = await _f.Cadastrar();
        await _f.Com(a.token).PutAsJsonAsync("/api/Perfil", Perfil());
        await AssertEnvelopeDeErro(await _f.Com(await _f.LoginAdmin()).GetAsync("/api/Perfil"), 404);
        Assert.Equal(HttpStatusCode.NotFound, (await _f.Com(await _f.LoginAdmin()).GetAsync($"/api/Perfil/{a.id}")).StatusCode);
    }

    [Fact]
    public void Modelo_PerfilTemUnicoPorUsuario_E_CascadeNoBanco()
    {
        using var scope = _f.Services.CreateScope();
        var tipo = scope.ServiceProvider.GetRequiredService<AppDbContext>().Model.FindEntityType(typeof(PerfilFinanceiro))!;
        Assert.Contains(tipo.GetIndexes(), i => i.IsUnique && i.Properties.Single().Name == nameof(PerfilFinanceiro.UsuarioId));
        Assert.Equal(DeleteBehavior.Cascade, tipo.GetForeignKeys().Single().DeleteBehavior);
    }

    // ---- Validação

    [Theory]
    [InlineData("rendaBruta")]
    [InlineData("rendaLiquida")]
    [InlineData("despesasFixas")]
    [InlineData("parcelasDividas")]
    [InlineData("tempoServicoMeses")]
    [InlineData("tempoRegistroMeses")]
    public async Task CampoObrigatorioAusente_Retorna400(string campo)
    {
        var corpo = Perfil(); corpo.Remove(campo);
        var u = await _f.Cadastrar();
        await AssertEnvelopeDeErro(await _f.Com(u.token).PostAsJsonAsync("/api/Perfil/analisar", corpo), 400, "obrigat");
        await AssertEnvelopeDeErro(await _f.Com(u.token).PutAsJsonAsync("/api/Perfil", corpo), 400, "obrigat");
    }

    [Theory]
    [InlineData("rendaBruta", 10_000_000.01, 400)]
    [InlineData("rendaBruta", 10_000_000, 200)]
    [InlineData("rendaLiquida", -1, 400)]
    [InlineData("despesasFixas", 10_000_001, 400)]
    [InlineData("despesasFixas", 0, 200)]
    [InlineData("parcelasDividas", -0.01, 400)]
    [InlineData("rendaAdicional", 10_000_001, 400)]
    [InlineData("reservaFinanceira", 10_000_001, 400)]
    [InlineData("tempoServicoMeses", 601, 400)]
    [InlineData("tempoServicoMeses", 600, 200)]
    [InlineData("tempoRegistroMeses", -1, 400)]
    [InlineData("tempoRegistroMeses", 0, 200)]
    public async Task Limites_DosCampos(string campo, double valor, int esperado)
    {
        var u = await _f.Cadastrar();
        var corpo = Perfil(p => p[campo] = campo.StartsWith("tempo") ? (int)valor : (decimal)valor);
        var r = await _f.Com(u.token).PostAsJsonAsync("/api/Perfil/analisar", corpo);
        Assert.Equal(esperado, (int)r.StatusCode);
        if (esperado == 400) await AssertEnvelopeDeErro(r, 400);
    }

    [Fact]
    public async Task RendaZerada_Retorna400()
    {
        var u = await _f.Cadastrar();
        await AssertEnvelopeDeErro(await _f.Com(u.token).PostAsJsonAsync("/api/Perfil/analisar", Perfil(p => { p["rendaBruta"] = 0; p["rendaLiquida"] = 0; })), 400, "renda");
        // renda adicional soma e destrava
        Assert.Equal(HttpStatusCode.OK, (await _f.Com(u.token).PostAsJsonAsync("/api/Perfil/analisar", Perfil(p => { p["rendaBruta"] = 0; p["rendaLiquida"] = 0; p["rendaAdicional"] = 3000; }))).StatusCode);
    }

    [Theory]
    [InlineData(100000, 100000, 1, 12)]      // entrada igual ao imóvel
    [InlineData(100000, 0, 0.009, 12)]       // taxa abaixo do mínimo
    [InlineData(100000, 0, 15.01, 12)]
    [InlineData(100000, 0, 1, 421)]
    [InlineData(100_000_001, 0, 1, 12)]
    public async Task ObjetivoInvalido_Retorna400(decimal imovel, decimal entrada, decimal taxa, int prazo)
    {
        var u = await _f.Cadastrar();
        await AssertEnvelopeDeErro(await _f.Com(u.token).PostAsJsonAsync("/api/Perfil/analisar", ComObjetivo(imovel, entrada, taxa, prazo)), 400);
    }

    [Fact]
    public async Task ObjetivoIncompleto_Retorna400_E_NaoAceitaCamposExtras()
    {
        var u = await _f.Cadastrar();
        var c = _f.Com(u.token);
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Perfil/analisar", Perfil(p => p["objetivo"] = new { valorImovel = 100000 })), 400, "objetivo");
        // idade e cota não existem: campos extras são ignorados e nada é devolvido sobre eles
        var r = await c.PostAsJsonAsync("/api/Perfil/analisar", Perfil(p => { p["idade"] = 30; p["cota"] = 0.8; }));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var texto = await r.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\"idade\"", texto, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"cota\"", texto, StringComparison.OrdinalIgnoreCase);
    }

    // ---- Privacidade: nada de dado de perfil em log

    [Fact]
    public async Task DadosDoPerfil_NuncaAparecemNosLogs()
    {
        var u = await _logs.Cadastrar();
        var c = _logs.Com(u.token);
        // valores-sentinela fáceis de procurar
        var corpo = Perfil(p => { p["rendaBruta"] = 987654.32m; p["despesasFixas"] = 123456.78m; p["reservaFinanceira"] = 777555.11m; });
        await c.PostAsJsonAsync("/api/Perfil/analisar", corpo);
        await c.PutAsJsonAsync("/api/Perfil", corpo);
        await c.GetAsync("/api/Perfil");
        // requisição inválida (valor acima do limite) e JSON malformado contendo os valores
        await c.PostAsJsonAsync("/api/Perfil/analisar", Perfil(p => { p["rendaBruta"] = 987654321.99m; }));
        await c.PostAsync("/api/Perfil/analisar", new StringContent("{ \"rendaBruta\": 987654.32, quebrado", Encoding.UTF8, "application/json"));
        await c.DeleteAsync("/api/Perfil");

        var todas = string.Join("\n", _logs.Logs.Linhas);
        Assert.True(_logs.Logs.Linhas.Count > 10, "a captura de logs precisa estar funcionando");
        foreach (var sentinela in new[] { "987654", "123456.78", "123456,78", "777555", "rendaBruta", "despesasFixas" })
            Assert.DoesNotContain(sentinela, todas, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ErroInterno_NaAnalise_NaoLogaOCorpoDaRequisicao()
    {
        var u = await _falha.Cadastrar();
        var r = await _falha.Com(u.token).PostAsJsonAsync("/api/Perfil/analisar", Perfil(p => p["rendaBruta"] = 987654.32m));
        await AssertEnvelopeDeErro(r, 500);
        var todas = string.Join("\n", _falha.Logs.Linhas);
        Assert.Contains("falha simulada", todas);   // o erro é logado...
        Assert.DoesNotContain("987654", todas);     // ...sem o corpo da requisição
        Assert.DoesNotContain("falha simulada", await r.Content.ReadAsStringAsync());
    }
}
