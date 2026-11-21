using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Calculo;
using Xunit;
using static ApiHelpers;

public class FabricaRateLimitExtra : Fabrica { protected override bool LimitesAltos => false; }

/// <summary>Domínio: amortização extra.</summary>
public class AmortizacaoExtraDominioTests
{
    private static ISistemaAmortizacao Sistema(TipoFinanciamento t) => t == TipoFinanciamento.Sac ? new SacCalculator() : new PriceCalculator();
    private static CronogramaComAportes Calcular(TipoFinanciamento t, decimal financiado, decimal taxaPct, int prazo, PlanoAporte plano) =>
        new CalculadoraAmortizacaoExtra().Calcular(Sistema(t), financiado, taxaPct / 100m, prazo, plano);
    private static PlanoAporte Plano(TipoAporte tipo, decimal valor, int mes, EfeitoAporte efeito) => new(tipo, valor, mes, efeito);

    public static IEnumerable<object[]> Cenarios() =>
        from t in new[] { TipoFinanciamento.Sac, TipoFinanciamento.Price }
        from e in new[] { EfeitoAporte.ReduzirPrazo, EfeitoAporte.ReduzirParcela }
        from c in new[] { (200000m, 1m, 360), (80000m, 0.85m, 12), (500000m, 1.5m, 420), (1m, 0.01m, 1) }
        select new object[] { t, e, c.Item1, c.Item2, c.Item3 };

    [Theory]
    [MemberData(nameof(Cenarios))]
    public void AporteZero_ResultadoIgualAoCronogramaOriginal(TipoFinanciamento t, EfeitoAporte efeito, decimal financiado, decimal taxa, int prazo)
    {
        var original = Sistema(t).CalcularParcelas(financiado, taxa / 100m, prazo);
        var r = Calcular(t, financiado, taxa, prazo, Plano(TipoAporte.Mensal, 0m, 1, efeito));

        Assert.Equal(prazo, r.Prazo);
        for (int i = 0; i < prazo; i++)
        {
            var o = original[i]; var c = r.Parcelas[i];
            Assert.Equal((o.Valor, o.Juros, o.Amortizacao, o.SaldoDevedor, o.SaldoAposPagamento), (c.Valor, c.Juros, c.Amortizacao, c.SaldoDevedor, c.SaldoAposPagamento));
            Assert.Equal(0m, c.AmortizacaoExtra);
        }
        Assert.Equal(original.Sum(p => p.Juros), r.TotalJuros);
        Assert.Equal(original.Sum(p => p.Valor), r.TotalPago);
    }

    [Fact]
    public void CasoCalculadoAMao_Sac_12000_1Porcento_4Meses_AporteUnicoDe3000NoMes1_ReduzirPrazo()
    {
        // Original: amortização 3000. Juros 120 + 90 + 60 + 30 = 300. Total pago 12300.
        // Com aporte de 3000 no mês 1 (depois da parcela 1): saldo 12000 - 3000 - 3000 = 6000.
        // Mês 2: juros 60, amortização 3000 (saldo 3000). Mês 3: juros 30, amortização 3000 (saldo 0). Termina no mês 3.
        // Juros 120 + 60 + 30 = 210; economia de 90 em juros e 1 mês. Total pago 3120 + 3060 + 3030 + 3000 = 12210.
        var r = Calcular(TipoFinanciamento.Sac, 12000m, 1m, 4, Plano(TipoAporte.Unica, 3000m, 1, EfeitoAporte.ReduzirPrazo));
        Assert.Equal(3, r.Prazo);
        Assert.Equal([3120m, 3060m, 3030m], r.Parcelas.Select(p => p.Valor));
        Assert.Equal([3000m, 0m, 0m], r.Parcelas.Select(p => p.AmortizacaoExtra));
        Assert.Equal([6000m, 3000m, 0m], r.Parcelas.Select(p => p.SaldoAposPagamento));
        Assert.Equal(210m, r.TotalJuros);
        Assert.Equal(12210m, r.TotalPago);
        Assert.Equal(3000m, r.TotalAportes);
        Assert.Null(r.NovaParcelaInicial);   // em ReduzirPrazo a parcela não muda
    }

    [Fact]
    public void CasoCalculadoAMao_Sac_12000_1Porcento_4Meses_AporteUnicoDe3000NoMes1_ReduzirParcela()
    {
        // Mês 1: amortização 3000, aporte 3000, saldo 6000. Prazo mantido: restam 3 meses, amortização nova = 6000 / 3 = 2000.
        // Parcelas: 3120, 2060 (60 + 2000), 2040 (40 + 2000), 2020 (20 + 2000). Juros 120 + 60 + 40 + 20 = 240.
        var r = Calcular(TipoFinanciamento.Sac, 12000m, 1m, 4, Plano(TipoAporte.Unica, 3000m, 1, EfeitoAporte.ReduzirParcela));
        Assert.Equal(4, r.Prazo);
        Assert.Equal([3120m, 2060m, 2040m, 2020m], r.Parcelas.Select(p => p.Valor));
        Assert.Equal(240m, r.TotalJuros);
        Assert.Equal(2060m, r.NovaParcelaInicial);
    }

    [Theory]
    [MemberData(nameof(Cenarios))]
    public void Invariantes_SaldoNuncaNegativo_UltimoSaldoZero_SomaFechaOFinanciado(TipoFinanciamento t, EfeitoAporte efeito, decimal financiado, decimal taxa, int prazo)
    {
        foreach (var tipo in new[] { TipoAporte.Mensal, TipoAporte.Unica })
        {
            var mes = Math.Max(1, prazo / 3);
            var r = Calcular(t, financiado, taxa, prazo, Plano(tipo, Math.Max(0.01m, financiado / 50m), mes, efeito));
            Assert.All(r.Parcelas, p => { Assert.True(p.SaldoAposPagamento >= 0 && p.SaldoDevedor >= 0 && p.AmortizacaoExtra >= 0 && p.Amortizacao >= 0); Assert.Equal(p.Juros + p.Amortizacao, p.Valor); });
            Assert.Equal(0m, r.Parcelas[^1].SaldoAposPagamento);
            Assert.Equal(financiado, r.Parcelas.Sum(p => p.Amortizacao + p.AmortizacaoExtra));
            Assert.True(r.Prazo <= prazo);
            if (efeito == EfeitoAporte.ReduzirParcela && r.Parcelas.Count == prazo)
                Assert.Equal(prazo, r.Prazo);
        }
    }

    [Theory]
    [InlineData(TipoFinanciamento.Sac)]
    [InlineData(TipoFinanciamento.Price)]
    public void ReduzirPrazo_NuncaAumentaOPrazo_EJurosEconomizadosCrescemComOValorEComAAntecipacao(TipoFinanciamento t)
    {
        var original = Sistema(t).CalcularParcelas(200000m, 0.01m, 360);
        var jurosOriginal = original.Sum(p => p.Juros);

        decimal anterior = 0m;
        foreach (var valor in new[] { 100m, 500m, 1000m, 5000m, 20000m })   // mais aporte, mais economia
        {
            var r = Calcular(t, 200000m, 1m, 360, Plano(TipoAporte.Mensal, valor, 1, EfeitoAporte.ReduzirPrazo));
            var economia = jurosOriginal - r.TotalJuros;
            Assert.True(economia >= anterior, $"valor {valor}: {economia} < {anterior}");
            Assert.True(r.Prazo <= 360);
            anterior = economia;
        }

        anterior = decimal.MaxValue;
        foreach (var mes in new[] { 1, 12, 60, 120, 240 })   // quanto mais tarde o aporte único, menor a economia
        {
            var r = Calcular(t, 200000m, 1m, 360, Plano(TipoAporte.Unica, 30000m, mes, EfeitoAporte.ReduzirPrazo));
            var economia = jurosOriginal - r.TotalJuros;
            Assert.True(economia >= 0 && economia <= anterior, $"mês {mes}: {economia} > {anterior}");
            anterior = economia;
        }
    }

    [Theory]
    [InlineData(TipoFinanciamento.Sac)]
    [InlineData(TipoFinanciamento.Price)]
    public void ReduzirParcela_MantemOPrazo_ReduzAParcela_EEconomizaJuros(TipoFinanciamento t)
    {
        var original = Sistema(t).CalcularParcelas(200000m, 0.01m, 360);
        var r = Calcular(t, 200000m, 1m, 360, Plano(TipoAporte.Unica, 50000m, 12, EfeitoAporte.ReduzirParcela));
        Assert.Equal(360, r.Prazo);
        Assert.True(r.NovaParcelaInicial < original[12].Valor);                 // parcela do mês 13 caiu
        Assert.True(original.Sum(p => p.Juros) > r.TotalJuros);
        Assert.Equal(original[11].Valor, r.Parcelas[11].Valor);                 // até o aporte, tudo igual
    }

    [Fact]
    public void Price_ReduzirPrazo_MantemAParcelaFixa_Sac_MantemAAmortizacaoConstante()
    {
        var price = Calcular(TipoFinanciamento.Price, 200000m, 1m, 360, Plano(TipoAporte.Mensal, 1000m, 1, EfeitoAporte.ReduzirPrazo));
        Assert.All(price.Parcelas.Take(price.Prazo - 1), p => Assert.InRange(p.Valor, 2057.20m, 2057.26m));

        var sac = Calcular(TipoFinanciamento.Sac, 120000m, 1m, 120, Plano(TipoAporte.Mensal, 500m, 1, EfeitoAporte.ReduzirPrazo));
        Assert.All(sac.Parcelas.Take(sac.Prazo - 1), p => Assert.InRange(p.Amortizacao, 999.99m, 1000.01m));
    }

    [Fact]
    public void AporteMaiorQueOSaldo_EhLimitadoAoSaldo_ENaoSobraNada()
    {
        var r = Calcular(TipoFinanciamento.Price, 100000m, 1m, 120, Plano(TipoAporte.Unica, 5_000_000m, 2, EfeitoAporte.ReduzirPrazo));
        Assert.Equal(2, r.Prazo);
        Assert.Equal(0m, r.Parcelas[^1].SaldoAposPagamento);
        Assert.Equal(100000m, r.Parcelas.Sum(p => p.Amortizacao + p.AmortizacaoExtra));
        Assert.True(r.TotalAportes < 100000m);
    }

    [Fact]
    public void AporteNoUltimoMes_NaoTemEfeito()
    {
        var original = Sistema(TipoFinanciamento.Sac).CalcularParcelas(12000m, 0.01m, 4);
        var r = Calcular(TipoFinanciamento.Sac, 12000m, 1m, 4, Plano(TipoAporte.Unica, 1000m, 4, EfeitoAporte.ReduzirPrazo));
        Assert.Equal(0m, r.TotalAportes);
        Assert.Equal(original.Sum(p => p.Valor), r.TotalPago);
    }

    [Theory]
    [InlineData("mensal", true, TipoAporte.Mensal)]
    [InlineData("UNICA", true, TipoAporte.Unica)]
    [InlineData("Única", true, TipoAporte.Unica)]
    [InlineData("semanal", false, default(TipoAporte))]
    public void TipoDoAporte_AceitaSemDiferenciarCaixaOuAcento(string texto, bool esperado, TipoAporte tipo)
    {
        Assert.Equal(esperado, AporteTextos.TryParse(texto, out TipoAporte r));
        if (esperado) Assert.Equal(tipo, r);
    }
}

/// <summary>HTTP: POST /api/Simulacao/amortizacao-extra.</summary>
public class AmortizacaoExtraApiTests : IClassFixture<Fabrica>
{
    private readonly Fabrica _f;
    public AmortizacaoExtraApiTests(Fabrica f) { _f = f; }

    private static Dictionary<string, object?> Corpo(string sistema = "PRICE", object? aporte = null) => new()
    {
        ["valorImovel"] = 300000, ["valorEntrada"] = 60000, ["taxaJuros"] = 1, ["prazoFinanciamento"] = 120, ["tipoFinanciamento"] = sistema,
        ["amortizacaoExtra"] = aporte ?? new { tipo = "Mensal", valor = 500, mesInicial = 1, efeito = "ReduzirPrazo" }
    };

    [Fact]
    public async Task ReduzirPrazo_DevolveOsCamposPedidos_NoEnvelope()
    {
        var r = await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/amortizacao-extra", Corpo());
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var d = (await r.LerJson()).GetProperty("data");
        foreach (var campo in new[] { "original", "comAportes", "jurosEconomizados", "mesesEconomizados", "novoPrazo", "totalPagoOriginal", "totalPagoComAportes", "novaParcelaInicial" })
            Assert.True(d.TryGetProperty(campo, out _), campo);
        Assert.True(d.GetProperty("jurosEconomizados").GetDecimal() > 0);
        Assert.True(d.GetProperty("mesesEconomizados").GetInt32() > 0);
        Assert.Equal(120 - d.GetProperty("mesesEconomizados").GetInt32(), d.GetProperty("novoPrazo").GetInt32());
        Assert.Equal(d.GetProperty("novoPrazo").GetInt32(), d.GetProperty("comAportes").GetProperty("parcelas").GetArrayLength());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, d.GetProperty("novaParcelaInicial").ValueKind);
        var ultima = d.GetProperty("comAportes").GetProperty("parcelas").EnumerateArray().Last();
        Assert.Equal(0m, ultima.GetProperty("saldoAposPagamento").GetDecimal());
        // economia confere com os totais
        Assert.Equal(d.GetProperty("original").GetProperty("totalJuros").GetDecimal() - d.GetProperty("comAportes").GetProperty("totalJuros").GetDecimal(), d.GetProperty("jurosEconomizados").GetDecimal());
        Assert.Equal(d.GetProperty("totalPagoOriginal").GetDecimal() - d.GetProperty("totalPagoComAportes").GetDecimal(), d.GetProperty("jurosEconomizados").GetDecimal());
    }

    [Fact]
    public async Task ReduzirParcela_MantemOPrazo_E_TrazNovaParcelaInicial()
    {
        var corpo = Corpo("SAC", new { tipo = "Unica", valor = 40000, mesInicial = 12, efeito = "ReduzirParcela" });
        var d = (await (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/amortizacao-extra", corpo)).LerJson()).GetProperty("data");
        Assert.Equal(120, d.GetProperty("novoPrazo").GetInt32());
        Assert.Equal(0, d.GetProperty("mesesEconomizados").GetInt32());
        var original = d.GetProperty("original").GetProperty("parcelas");
        var nova = d.GetProperty("novaParcelaInicial").GetDecimal();
        Assert.True(nova < original[12].GetProperty("valor").GetDecimal());
        Assert.Equal(nova, d.GetProperty("comAportes").GetProperty("parcelas")[12].GetProperty("valor").GetDecimal());
    }

    [Fact]
    public async Task CustosHerdadosSaoIgnorados_EOriginalSaiSemCustos()
    {
        var corpo = Corpo(); corpo["custos"] = new { usarReferenciaDidatica = true };
        var d = (await (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/amortizacao-extra", corpo)).LerJson()).GetProperty("data");
        Assert.Equal(System.Text.Json.JsonValueKind.Null, d.GetProperty("original").GetProperty("custos").ValueKind);
    }

    [Theory]
    [InlineData("mensal", "reduzirprazo")]
    [InlineData("Unica", "ReduzirParcela")]
    [InlineData("Única", "REDUZIRPRAZO")]
    public async Task TipoEEfeito_SemDiferenciarCaixa(string tipo, string efeito)
    {
        var corpo = Corpo(aporte: new { tipo, valor = 300, mesInicial = 6, efeito });
        Assert.Equal(HttpStatusCode.OK, (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/amortizacao-extra", corpo)).StatusCode);
    }

    [Theory]
    [InlineData("Mensal", 0, 1, "ReduzirPrazo")]                // valor zero
    [InlineData("Mensal", -5, 1, "ReduzirPrazo")]               // valor negativo
    [InlineData("Mensal", 300001, 1, "ReduzirPrazo")]           // acima do valor do imóvel
    [InlineData("Mensal", 500, 0, "ReduzirPrazo")]              // mês 0
    [InlineData("Mensal", 500, 121, "ReduzirPrazo")]            // além do prazo
    [InlineData("Semanal", 500, 1, "ReduzirPrazo")]             // tipo inválido
    [InlineData("Mensal", 500, 1, "Dobrar")]                    // efeito inválido
    public async Task AporteInvalido_Retorna400NoEnvelope(string tipo, decimal valor, int mes, string efeito)
    {
        var corpo = Corpo(aporte: new { tipo, valor, mesInicial = mes, efeito });
        await AssertEnvelopeDeErro(await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/amortizacao-extra", corpo), 400);
    }

    [Fact]
    public async Task ValorIgualAoDoImovel_EMesNoUltimoPrazo_SaoAceitos()
    {
        Assert.Equal(HttpStatusCode.OK, (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/amortizacao-extra", Corpo(aporte: new { tipo = "Unica", valor = 300000, mesInicial = 120, efeito = "ReduzirPrazo" }))).StatusCode);
    }

    [Fact]
    public async Task SemObjetoAporte_OuSimulacaoInvalida_Retorna400()
    {
        var c = _f.CreateClient();
        var semAporte = Corpo(); semAporte.Remove("amortizacaoExtra");
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/amortizacao-extra", semAporte), 400);
        var entradaMaior = Corpo(); entradaMaior["valorEntrada"] = 300000;
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/amortizacao-extra", entradaMaior), 400, "entrada");
        var tipoRuim = Corpo("XYZ");
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/amortizacao-extra", tipoRuim), 400);
    }

    [Fact]
    public async Task UsaOMesmoRateLimitDaSimulacaoAnonima()
    {
        using var f = new FabricaRateLimitExtra();
        var c = f.CreateClient();
        for (int i = 0; i < 30; i++)
            Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/Simulacao/amortizacao-extra", Corpo())).StatusCode);
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/amortizacao-extra", Corpo()), 429);
    }
}
