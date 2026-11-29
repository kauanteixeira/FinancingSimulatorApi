using System.Net;
using System.Net.Http.Json;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Calculo;
using Xunit;
using static ApiHelpers;

public class FabricaRateLimitReversa : Fabrica { protected override bool LimitesAltos => false; }

/// <summary>Domínio: fórmulas da simulação reversa.</summary>
public class SimuladorReversoTests
{
    [Fact]
    public void Price_FormulaConhecida_PMTde200mil_1Porcento_360Meses()
    {
        // PMT de 200.000 a 1% por 360 meses = 2057,2251; a fórmula inversa devolve 200.000.
        var financiavel = SimuladorReverso.FinanciavelPrice(2057.2251m, 0.01m, 360);
        Assert.InRange(financiavel, 199999.9m, 200000.1m);
    }

    [Fact]
    public void Sac_FormulaConhecida_PrimeiraParcelaDe100mil_1Porcento_360Meses()
    {
        // 1ª parcela SAC de 100.000 a 1% por 360 meses = 100000/360 + 1000 = 1277,7777...
        var financiavel = SimuladorReverso.FinanciavelSac(100000m / 360m + 1000m, 0.01m, 360);
        Assert.InRange(financiavel, 99999.99m, 100000.01m);
    }

    [Fact]
    public void Calcular_SomaEntrada_ETruncaCentavos_ELimitaAoTeto()
    {
        var normal = SimuladorReverso.Calcular(TipoFinanciamento.Price, 2057.2251m, 0.01m, 360, 50000m);
        Assert.False(normal.LimitadoAoTeto);
        Assert.Equal(normal.ValorFinanciavel + 50000m, normal.ImovelMaximo);
        Assert.Equal(normal.ValorFinanciavel, Math.Floor(normal.ValorFinanciavel * 100) / 100);   // sem fração de centavo

        var teto = SimuladorReverso.Calcular(TipoFinanciamento.Sac, 10_000_000m, 0.0001m, 420, 1000m);
        Assert.True(teto.LimitadoAoTeto);
        Assert.Equal(100_000_000m, teto.ImovelMaximo);
        Assert.Equal(100_000_000m - 1000m, teto.ValorFinanciavel);
    }
}

/// <summary>HTTP: POST /api/Simulacao/reversa e ida e volta com o simulador direto.</summary>
public class ReversaApiTests : IClassFixture<Fabrica>
{
    private readonly Fabrica _f;
    public ReversaApiTests(Fabrica f) { _f = f; }

    private static object Corpo(decimal parcela = 2500, decimal taxa = 1, int prazo = 360, decimal? entrada = 50000) =>
        entrada == null ? new { parcelaMaxima = parcela, taxaJuros = taxa, prazoMeses = prazo }
                        : new { parcelaMaxima = parcela, taxaJuros = taxa, prazoMeses = prazo, valorEntrada = entrada };

    private async Task<System.Text.Json.JsonElement> Reversa(object corpo) =>
        (await (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/reversa", corpo)).LerJson()).GetProperty("data");

    [Fact]
    public async Task Reversa_Anonimo_DevolveSacEPrice_ComOsCamposPedidos()
    {
        var r = await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/reversa", Corpo());
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var d = (await r.LerJson()).GetProperty("data");
        foreach (var sistema in new[] { "sac", "price" })
            foreach (var campo in new[] { "valorFinanciavel", "imovelMaximo", "primeiraParcela", "totalJuros", "limitadoAoTeto" })
                Assert.True(d.GetProperty(sistema).TryGetProperty(campo, out _), $"{sistema}.{campo}");
        var texto = (await r.Content.ReadAsStringAsync()).ToLowerInvariant();
        Assert.DoesNotContain("cota", texto);       // sem avisos de cota (80%/70%)
        Assert.DoesNotContain("idade", texto.Replace("estabilidade", ""));
    }

    [Theory]
    [InlineData(2500, 1.0, 360, 50000)]
    [InlineData(1000, 0.85, 420, 0)]
    [InlineData(10000, 1.5, 120, 200000)]
    [InlineData(500, 0.5, 12, 1000)]
    [InlineData(35000, 2.0, 240, 0)]
    [InlineData(3000, 15, 360, 0)]
    public async Task IdaEVolta_SimularOFinanciavelDevolvido_ProduzPrimeiraParcelaIgualAParcelaMaxima(decimal parcela, decimal taxa, int prazo, decimal entrada)
    {
        var d = await Reversa(Corpo(parcela, taxa, prazo, entrada));
        foreach (var (sistema, tipo) in new[] { ("sac", "SAC"), ("price", "PRICE") })
        {
            var r = d.GetProperty(sistema);
            var financiavel = r.GetProperty("valorFinanciavel").GetDecimal();
            var imovel = r.GetProperty("imovelMaximo").GetDecimal();
            Assert.Equal(financiavel + entrada, imovel);

            // simulador direto com o imóvel devolvido
            var sim = await (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao",
                new { valorImovel = imovel, valorEntrada = entrada, taxaJuros = taxa, prazoFinanciamento = prazo, tipoFinanciamento = tipo })).LerJson();
            var primeira = sim.GetProperty("data").GetProperty("parcelas")[0].GetProperty("valor").GetDecimal();

            Assert.Equal(primeira, r.GetProperty("primeiraParcela").GetDecimal());
            Assert.True(primeira <= parcela, $"{tipo}: {primeira} passou de {parcela}");
            Assert.True(parcela - primeira < 0.02m, $"{tipo}: {primeira} longe de {parcela}");    // tolerância de centavos
            Assert.Equal(sim.GetProperty("data").GetProperty("totalJuros").GetDecimal(), r.GetProperty("totalJuros").GetDecimal());
        }
    }

    [Fact]
    public async Task Sac_FinanciaMenosQuePrice_ParaAMesmaParcelaInicial()
    {
        foreach (var (taxa, prazo) in new[] { (0.5m, 120), (1m, 360), (1.5m, 24), (0.01m, 420) })
        {
            var d = await Reversa(Corpo(3000, taxa, prazo, 0));
            Assert.True(d.GetProperty("sac").GetProperty("valorFinanciavel").GetDecimal() < d.GetProperty("price").GetProperty("valorFinanciavel").GetDecimal(), $"{taxa}/{prazo}");
        }
        // prazo de 1 mês: os dois sistemas coincidem
        var um = await Reversa(Corpo(3000, 1, 1, 0));
        Assert.Equal(um.GetProperty("sac").GetProperty("valorFinanciavel").GetDecimal(), um.GetProperty("price").GetProperty("valorFinanciavel").GetDecimal());
    }

    [Fact]
    public async Task Monotonicidade_PrazoMaiorFinanciaMais_TaxaMaiorFinanciaMenos()
    {
        decimal? anteriorSac = null, anteriorPrice = null;
        foreach (var prazo in new[] { 12, 60, 120, 240, 360, 420 })
        {
            var d = await Reversa(Corpo(3000, 1, prazo, 0));
            var sac = d.GetProperty("sac").GetProperty("valorFinanciavel").GetDecimal();
            var price = d.GetProperty("price").GetProperty("valorFinanciavel").GetDecimal();
            if (anteriorSac != null) { Assert.True(sac > anteriorSac); Assert.True(price > anteriorPrice); }
            (anteriorSac, anteriorPrice) = (sac, price);
        }

        anteriorSac = anteriorPrice = null;
        foreach (var taxa in new[] { 0.5m, 1m, 2m, 5m, 15m })
        {
            var d = await Reversa(Corpo(3000, taxa, 240, 0));
            var sac = d.GetProperty("sac").GetProperty("valorFinanciavel").GetDecimal();
            var price = d.GetProperty("price").GetProperty("valorFinanciavel").GetDecimal();
            if (anteriorSac != null) { Assert.True(sac < anteriorSac); Assert.True(price < anteriorPrice); }
            (anteriorSac, anteriorPrice) = (sac, price);
        }
    }

    [Fact]
    public async Task Monotonicidade_ParcelaMaiorEEntradaMaiorAumentamOImovel()
    {
        var a = await Reversa(Corpo(2000, 1, 240, 0));
        var b = await Reversa(Corpo(2500, 1, 240, 0));
        var c = await Reversa(Corpo(2500, 1, 240, 30000));
        Assert.True(b.GetProperty("price").GetProperty("imovelMaximo").GetDecimal() > a.GetProperty("price").GetProperty("imovelMaximo").GetDecimal());
        Assert.Equal(b.GetProperty("price").GetProperty("imovelMaximo").GetDecimal() + 30000m, c.GetProperty("price").GetProperty("imovelMaximo").GetDecimal());
    }

    [Fact]
    public async Task Teto_LimitaOImovelEMarcaLimitadoAoTeto()
    {
        var d = await Reversa(Corpo(10_000_000, 0.01m, 420, 1000));
        foreach (var s in new[] { "sac", "price" })
        {
            Assert.True(d.GetProperty(s).GetProperty("limitadoAoTeto").GetBoolean());
            Assert.Equal(100_000_000m, d.GetProperty(s).GetProperty("imovelMaximo").GetDecimal());
        }
        Assert.False((await Reversa(Corpo())).GetProperty("price").GetProperty("limitadoAoTeto").GetBoolean());
    }

    [Fact]
    public async Task EntradaOpcional_PadraoZero_ENosLimites()
    {
        var semEntrada = await Reversa(Corpo(2500, 1, 360, null));
        var comZero = await Reversa(Corpo(2500, 1, 360, 0));
        Assert.Equal(comZero.GetRawText(), semEntrada.GetRawText());
        Assert.Equal(HttpStatusCode.OK, (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/reversa", Corpo(0.01m, 0.01m, 1, 100_000_000))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/reversa", Corpo(10_000_000, 15, 420, 0))).StatusCode);
    }

    [Theory]
    [InlineData(0, 1, 360, 0)]
    [InlineData(-5, 1, 360, 0)]
    [InlineData(10_000_001, 1, 360, 0)]
    [InlineData(2500, 0.009, 360, 0)]
    [InlineData(2500, 15.01, 360, 0)]
    [InlineData(2500, 1, 0, 0)]
    [InlineData(2500, 1, 421, 0)]
    [InlineData(2500, 1, 360, -1)]
    [InlineData(2500, 1, 360, 100_000_001)]
    public async Task EntradasInvalidas_Retornam400NoEnvelope(decimal parcela, decimal taxa, int prazo, decimal entrada)
    {
        await AssertEnvelopeDeErro(await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/reversa", Corpo(parcela, taxa, prazo, entrada)), 400);
    }

    [Fact]
    public async Task CamposObrigatoriosAusentes_Retornam400()
    {
        await AssertEnvelopeDeErro(await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/reversa", new { taxaJuros = 1, prazoMeses = 12 }), 400, "parcela");
        await AssertEnvelopeDeErro(await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/reversa", new { parcelaMaxima = 1000, prazoMeses = 12 }), 400, "taxa");
        await AssertEnvelopeDeErro(await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/reversa", new { parcelaMaxima = 1000, taxaJuros = 1 }), 400, "prazo");
    }

    [Fact]
    public async Task Reversa_UsaOMesmoRateLimitDaSimulacaoAnonima()
    {
        using var f = new FabricaRateLimitReversa();
        var c = f.CreateClient();
        for (int i = 0; i < 30; i++)
            Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/Simulacao/reversa", Corpo())).StatusCode);
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/reversa", Corpo()), 429);
    }
}
