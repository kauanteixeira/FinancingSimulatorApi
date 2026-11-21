using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using Xunit;
using static ApiHelpers;

public class FabricaLimiteDois : Fabrica
{
    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        base.ConfigureWebHost(b);
        b.UseSetting("LimitesSimulacao:MaximoSimulacoesSalvasPorUsuario", "2");
    }
}

/// <summary>Excluir, limite de simulações salvas e comparação de salvas.</summary>
public class GestaoSimulacoesTests : IClassFixture<Fabrica>, IClassFixture<FabricaLimiteDois>
{
    private readonly Fabrica _f; private readonly FabricaLimiteDois _dois;
    public GestaoSimulacoesTests(Fabrica f, FabricaLimiteDois dois) { _f = f; _dois = dois; }

    private static object Sim(string tipo = "SAC", decimal imovel = 300000, int prazo = 120, object? custos = null) =>
        custos == null
            ? new { valorImovel = imovel, valorEntrada = 60000, taxaJuros = 1, prazoFinanciamento = prazo, tipoFinanciamento = tipo }
            : new { valorImovel = imovel, valorEntrada = 60000, taxaJuros = 1, prazoFinanciamento = prazo, tipoFinanciamento = tipo, custos };

    private static async Task<int> Salvar(HttpClient c, object? corpo = null)
    {
        var r = await c.PostAsJsonAsync("/api/Simulacao/salvar", corpo ?? Sim());
        r.EnsureSuccessStatusCode();
        return (await (await c.GetAsync("/api/Simulacao/historico")).LerJson()).GetProperty("data")[0].GetProperty("id").GetInt32();
    }

    private static async Task<int> Contar(HttpClient c) =>
        (await (await c.GetAsync("/api/Simulacao/historico")).LerJson()).GetProperty("data").GetArrayLength();

    // ---- Excluir

    [Fact]
    public async Task Excluir_Anonimo401SemCorpo()
    {
        var r = await _f.CreateClient().DeleteAsync("/api/Simulacao/1");
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Equal("", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Dono_ExcluiAPropria_ESomeDoHistoricoEDoDetalhe()
    {
        var u = await _f.Cadastrar(); var c = _f.Com(u.token);
        var id = await Salvar(c);
        var r = await c.DeleteAsync($"/api/Simulacao/{id}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.True((await r.LerJson()).GetProperty("success").GetBoolean());
        Assert.Equal(0, await Contar(c));
        await AssertEnvelopeDeErro(await c.GetAsync($"/api/Simulacao/{id}"), 404);
        await AssertEnvelopeDeErro(await c.DeleteAsync($"/api/Simulacao/{id}"), 404);   // já excluída
    }

    [Fact]
    public async Task OutroUsuario_NaoExclui_403_EASimulacaoContinua()
    {
        var a = await _f.Cadastrar("Ana Dona"); var b = await _f.Cadastrar("Beto Intruso");
        var id = await Salvar(_f.Com(a.token));
        await AssertEnvelopeDeErro(await _f.Com(b.token).DeleteAsync($"/api/Simulacao/{id}"), 403);
        Assert.Equal(1, await Contar(_f.Com(a.token)));
    }

    [Fact]
    public async Task Admin_ExcluiQualquerSimulacao_E_Inexistente404()
    {
        var a = await _f.Cadastrar();
        var id = await Salvar(_f.Com(a.token));
        var admin = _f.Com(await _f.LoginAdmin());
        Assert.Equal(HttpStatusCode.OK, (await admin.DeleteAsync($"/api/Simulacao/{id}")).StatusCode);
        Assert.Equal(0, await Contar(_f.Com(a.token)));
        await AssertEnvelopeDeErro(await admin.DeleteAsync("/api/Simulacao/99999999"), 404);
    }

    // ---- Limite de 5

    [Fact]
    public async Task Limite_SextaSimulacaoRetorna409ComMensagem_ExcluirLiberaUmaVaga()
    {
        var u = await _f.Cadastrar(); var c = _f.Com(u.token);
        int primeira = 0;
        for (int i = 0; i < 5; i++) { var id = await Salvar(c); if (i == 0) primeira = id; }

        var sexta = await c.PostAsJsonAsync("/api/Simulacao/salvar", Sim());
        await AssertEnvelopeDeErro(sexta, 409);
        Assert.Equal("Você atingiu o limite de 5 simulações salvas. Exclua uma para salvar outra.", (await sexta.LerJson()).GetProperty("message").GetString());
        Assert.Equal(5, await Contar(c));

        Assert.Equal(HttpStatusCode.OK, (await c.DeleteAsync($"/api/Simulacao/{primeira}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/Simulacao/salvar", Sim())).StatusCode);
        Assert.Equal(5, await Contar(c));
    }

    [Fact]
    public async Task Limite_EPorUsuario_EAsRotasAnonimasNaoSaoAfetadas()
    {
        var a = await _f.Cadastrar("Ana Cheia"); var b = await _f.Cadastrar("Beto Vazio");
        for (int i = 0; i < 5; i++) await Salvar(_f.Com(a.token));
        Assert.Equal(HttpStatusCode.OK, (await _f.Com(b.token).PostAsJsonAsync("/api/Simulacao/salvar", Sim())).StatusCode);
        for (int i = 0; i < 8; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await _f.Com(a.token).PostAsJsonAsync("/api/Simulacao", Sim())).StatusCode);   // simular não salva
            Assert.Equal(HttpStatusCode.OK, (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao", Sim())).StatusCode);
        }
    }

    [Fact]
    public async Task SimulacaoInvalida_Retorna400_ENaoConsomeVaga()
    {
        var u = await _dois.Cadastrar(); var c = _dois.Com(u.token);
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/salvar", new { valorImovel = 1000, valorEntrada = 1000, taxaJuros = 1, prazoFinanciamento = 12, tipoFinanciamento = "SAC" }), 400);
        Assert.Equal(0, await Contar(c));
    }

    [Fact]
    public async Task Limite_EConfiguravel()
    {
        var u = await _dois.Cadastrar(); var c = _dois.Com(u.token);
        await Salvar(c); await Salvar(c);
        var r = await c.PostAsJsonAsync("/api/Simulacao/salvar", Sim());
        await AssertEnvelopeDeErro(r, 409, "limite de 2 simulações");
    }

    [Fact]
    public async Task Concorrencia_DuasOuMaisRequisicoesNaQuintaVaga_ResultamEmExatamenteUmaSalva()
    {
        var u = await _f.Cadastrar(); var c = _f.Com(u.token);
        for (int i = 0; i < 4; i++) await Salvar(c);

        var respostas = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => _f.Com(u.token).PostAsJsonAsync("/api/Simulacao/salvar", Sim())));

        Assert.Equal(1, respostas.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(7, respostas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(5, await Contar(c));
    }

    // ---- Comparar salvas

    [Fact]
    public async Task CompararSalvas_DuasSimulacoes_TrazMarcadoresDeMelhor()
    {
        var u = await _f.Cadastrar(); var c = _f.Com(u.token);
        var sac = await Salvar(c, Sim("SAC"));
        var price = await Salvar(c, Sim("PRICE"));

        var r = await c.PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = new[] { sac, price } });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var itens = (await r.LerJson()).GetProperty("data").GetProperty("simulacoes").EnumerateArray().ToList();
        Assert.Equal(2, itens.Count);
        Assert.Equal([sac, price], itens.Select(i => i.GetProperty("id").GetInt32()));
        foreach (var campo in new[] { "sistema", "valorImovel", "valorEntrada", "taxaJuros", "prazoMeses", "primeiraParcela", "totalPago", "totalJuros", "cetAnual", "menorTotalPago", "menorPrimeiraParcela", "dataCriacao" })
            Assert.True(itens[0].TryGetProperty(campo, out _), campo);
        var doSac = itens[0]; var doPrice = itens[1];
        Assert.Equal("SAC", doSac.GetProperty("sistema").GetString());
        Assert.True(doSac.GetProperty("menorTotalPago").GetBoolean());
        Assert.False(doPrice.GetProperty("menorTotalPago").GetBoolean());
        Assert.True(doPrice.GetProperty("menorPrimeiraParcela").GetBoolean());
        Assert.False(doSac.GetProperty("menorPrimeiraParcela").GetBoolean());
        Assert.Equal(JsonValueKind.Null, doSac.GetProperty("cetAnual").ValueKind);   // sem custos
    }

    [Fact]
    public async Task CompararSalvas_TresSimulacoes_ComCustos_TrazCetAnual_EEmpateMarcaTodos()
    {
        var u = await _f.Cadastrar(); var c = _f.Com(u.token);
        var a = await Salvar(c, Sim("SAC", custos: new { usarReferenciaDidatica = true }));
        var b = await Salvar(c, Sim("PRICE", custos: new { usarReferenciaDidatica = true }));
        var igual1 = await Salvar(c, Sim("SAC", 200000));
        var igual2 = await Salvar(c, Sim("SAC", 200000));

        var tres = (await (await c.PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = new[] { a, b, igual1 } })).LerJson()).GetProperty("data").GetProperty("simulacoes");
        Assert.Equal(3, tres.GetArrayLength());
        Assert.True(tres[0].GetProperty("cetAnual").GetDecimal() > 0);
        Assert.Equal(JsonValueKind.Null, tres[2].GetProperty("cetAnual").ValueKind);

        var empate = (await (await c.PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = new[] { igual1, igual2 } })).LerJson()).GetProperty("data").GetProperty("simulacoes");
        Assert.True(empate[0].GetProperty("menorTotalPago").GetBoolean() && empate[1].GetProperty("menorTotalPago").GetBoolean());
    }

    [Fact]
    public async Task CompararSalvas_SimulacaoAntigaSemParametrosJson_Funciona()
    {
        var u = await _f.Cadastrar(); var c = _f.Com(u.token);
        var nova = await Salvar(c);
        int antiga;
        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var s = new Simulacao { ValorImovel = 200000, ValorEntrada = 40000, PrazoMeses = 60, TaxaJuros = 0.9m, SistemaAmortizacao = "PRICE", UsuarioId = u.id };
            db.Simulacoes.Add(s); await db.SaveChangesAsync(); antiga = s.Id;
        }
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = new[] { nova, antiga } })).StatusCode);
    }

    [Fact]
    public async Task CompararSalvas_QuantidadeForaDeDoisATres_Retorna400()
    {
        var u = await _f.Cadastrar(); var c = _f.Com(u.token);
        var ids = new List<int>();
        for (int i = 0; i < 4; i++) ids.Add(await Salvar(c));
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = ids.Take(1) }), 400, "2 a 3");
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids }), 400, "2 a 3");
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = Array.Empty<int>() }), 400);
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { }), 400);
    }

    [Fact]
    public async Task CompararSalvas_IdsRepetidos_Retorna400()
    {
        var u = await _f.Cadastrar(); var c = _f.Com(u.token);
        var id = await Salvar(c); var outro = await Salvar(c);
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = new[] { id, id } }), 400, "repita");
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = new[] { id, outro, id } }), 400, "repita");
    }

    [Fact]
    public async Task CompararSalvas_IdDeOutroUsuario_Retorna403_EInexistente404_EAnonimo401()
    {
        var a = await _f.Cadastrar("Ana Comp"); var b = await _f.Cadastrar("Beto Comp");
        var minha = await Salvar(_f.Com(a.token)); var minha2 = await Salvar(_f.Com(a.token));
        var dele = await Salvar(_f.Com(b.token));
        await AssertEnvelopeDeErro(await _f.Com(a.token).PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = new[] { minha, dele } }), 403);
        await AssertEnvelopeDeErro(await _f.Com(a.token).PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = new[] { minha, minha2 + 9_999_999 } }), 404);
        var anon = await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/comparar-salvas", new { ids = new[] { minha, minha2 } });
        Assert.Equal(HttpStatusCode.Unauthorized, anon.StatusCode);
        Assert.Equal("", await anon.Content.ReadAsStringAsync());
    }
}
