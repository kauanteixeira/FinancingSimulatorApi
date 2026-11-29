using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Calculo;
using SimuladorFinanciamentoApi.Domain.Custos;
using Xunit;
using static ApiHelpers;

/// <summary>Domínio: parcela real e CET.</summary>
public class CalculadoraCustosTests
{
    private static readonly CustosAdicionais Zero = new(0, 0, 0, 0, 0, 0, false);
    private static readonly CustosAdicionais Didatico = new(0.03m, 0.012m, 25m, 2m, 1.5m, 3500m, true);

    private static ISistemaAmortizacao Sistema(TipoFinanciamento t) => t == TipoFinanciamento.Sac ? new SacCalculator() : new PriceCalculator();

    private static (List<Parcela> parcelas, ResultadoCustos r) Calcular(TipoFinanciamento t, decimal imovel, decimal entrada, decimal taxaPct, int prazo, CustosAdicionais c)
    {
        var financiado = imovel - entrada;
        var parcelas = Sistema(t).CalcularParcelas(financiado, taxaPct / 100m, prazo);
        return (parcelas, new CalculadoraCustos().Calcular(imovel, entrada, financiado, parcelas, c));
    }

    // Independente da implementação: Newton sobre o valor presente, em double.
    private static double Npv(double r, double entrada, IEnumerable<double> saidas)
    {
        double soma = -entrada; int k = 1;
        foreach (var s in saidas) soma += s / Math.Pow(1 + r, k++);
        return soma;
    }

    [Fact]
    public void CasoCalculadoAMao_Sac_12000_1Porcento_2Meses()
    {
        // imóvel 20.000, entrada 8.000, financiado 12.000, SAC 1% a.m., 2 meses.
        // Parcelas: 6120,00 e 6060,00. Saldos de abertura: 12000 e 6000.
        // MIP 0,03%: 12000*0,0003 = 3,60 e 6000*0,0003 = 1,80. DFI 0,012%: 20000*0,00012 = 2,40 por mês. Tarifa 25,00.
        // Encargos: 6120+3,60+2,40+25 = 6151,00 e 6060+1,80+2,40+25 = 6089,20. Total 12240,20.
        // ITBI 2% = 400. Registro 1,5% = 300. Avaliação 3500. Custos iniciais 4200.
        var (p, r) = Calcular(TipoFinanciamento.Sac, 20000m, 8000m, 1m, 2, Didatico);

        Assert.Equal(3.60m, p[0].SeguroMip); Assert.Equal(1.80m, p[1].SeguroMip);
        Assert.All(p, x => { Assert.Equal(2.40m, x.SeguroDfi); Assert.Equal(25.00m, x.TaxaAdministracao); });
        Assert.Equal(6151.00m, p[0].EncargoTotal); Assert.Equal(6089.20m, p[1].EncargoTotal);

        Assert.Equal(5.40m, r.TotalSeguroMip); Assert.Equal(4.80m, r.TotalSeguroDfi); Assert.Equal(50m, r.TotalTaxaAdministracao);
        Assert.Equal(12240.20m, r.TotalPagoFinanciamento);
        Assert.Equal(400m, r.Itbi); Assert.Equal(300m, r.RegistroEscritura); Assert.Equal(3500m, r.Avaliacao);
        Assert.Equal(4200m, r.CustosIniciais);
        Assert.Equal(24440.20m, r.CustoTotalOperacao);   // 8000 + 12240,20 + 4200
        Assert.Equal(12200m, r.EntradaRealNecessaria);   // 8000 + 4200
        Assert.True(r.ReferenciaDidatica);

        // CET: entra 12000 - 3500 = 8500 no mês 0; saem 6151,00 e 6089,20. Confere pelo valor presente, com a taxa devolvida.
        var mensal = (double)r.CetMensal! / 100.0;
        Assert.InRange(mensal, 0.28, 0.285);
        Assert.True(Math.Abs(Npv(mensal, 8500, [6151.00, 6089.20])) < 1e-6);
        Assert.Equal(((Math.Pow(1 + mensal, 12) - 1) * 100), (double)r.CetAnual!, 6);
    }

    [Theory]
    [InlineData(TipoFinanciamento.Sac, 300000, 60000, 1.0, 120)]
    [InlineData(TipoFinanciamento.Price, 300000, 60000, 1.0, 120)]
    [InlineData(TipoFinanciamento.Price, 500000, 0, 0.85, 420)]
    [InlineData(TipoFinanciamento.Sac, 100000, 99999, 15, 12)]
    [InlineData(TipoFinanciamento.Price, 100000000, 0, 0.01, 420)]
    [InlineData(TipoFinanciamento.Price, 100000, 10000, 15, 420)]
    public void SemCustos_CetMensalIgualATaxaDeJuros_EEncargoIgualAParcela(TipoFinanciamento t, double imovel, double entrada, double taxa, int prazo)
    {
        var (p, r) = Calcular(t, (decimal)imovel, (decimal)entrada, (decimal)taxa, prazo, Zero);
        Assert.InRange((double)r.CetMensal!, taxa - 1e-8, taxa + 1e-8);
        Assert.All(p, x => Assert.Equal(x.Valor, x.EncargoTotal));
        Assert.Equal(p.Sum(x => x.Valor), r.TotalPagoFinanciamento);
        Assert.Equal(0m, r.CustosIniciais);
        Assert.Equal((decimal)entrada + p.Sum(x => x.Valor), r.CustoTotalOperacao);
    }

    [Theory]
    [InlineData(TipoFinanciamento.Sac)]
    [InlineData(TipoFinanciamento.Price)]
    public void ComCustos_CetMaiorQueATaxa_E_CresceComAAvaliacao(TipoFinanciamento t)
    {
        var (_, semAvaliacao) = Calcular(t, 300000, 60000, 1m, 120, Didatico with { Avaliacao = 0 });
        var (_, comAvaliacao) = Calcular(t, 300000, 60000, 1m, 120, Didatico);
        Assert.True(semAvaliacao.CetMensal > 1m);
        Assert.True(comAvaliacao.CetMensal > semAvaliacao.CetMensal);
        Assert.True(comAvaliacao.CetAnual > semAvaliacao.CetAnual);
    }

    [Theory]
    [InlineData(TipoFinanciamento.Sac)]
    [InlineData(TipoFinanciamento.Price)]
    public void Seguros_NaoAlteramSaldoNemCronogramaDeAmortizacao(TipoFinanciamento t)
    {
        var sem = Sistema(t).CalcularParcelas(240000m, 0.01m, 120);
        var (com, _) = Calcular(t, 300000, 60000, 1m, 120, Didatico);
        for (int i = 0; i < sem.Count; i++)
        {
            Assert.Equal(sem[i].SaldoDevedor, com[i].SaldoDevedor);
            Assert.Equal(sem[i].SaldoAposPagamento, com[i].SaldoAposPagamento);
            Assert.Equal(sem[i].Juros, com[i].Juros);
            Assert.Equal(sem[i].Amortizacao, com[i].Amortizacao);
            Assert.Equal(sem[i].Valor, com[i].Valor);
        }
        Assert.Equal(0m, com[^1].SaldoAposPagamento);
    }

    [Fact]
    public void Totais_BatemComAsSomasPorParcela()
    {
        var (p, r) = Calcular(TipoFinanciamento.Price, 400000, 80000, 0.9m, 240, Didatico);
        Assert.Equal(p.Sum(x => x.Valor + x.SeguroMip!.Value + x.SeguroDfi!.Value + x.TaxaAdministracao!.Value), r.TotalPagoFinanciamento);
        Assert.Equal(p.Sum(x => x.SeguroMip!.Value), r.TotalSeguroMip);
    }

    [Fact]
    public void Cet_Indefinido_QuandoAAvaliacaoConsomeTodoOValorFinanciado()
    {
        var (_, r) = Calcular(TipoFinanciamento.Sac, 1000, 0, 1m, 12, Zero with { Avaliacao = 1000 });
        Assert.Null(r.CetMensal);
        Assert.Null(r.CetAnual);
    }

    [Fact]
    public void ReferenciasDidaticas_Negativas_FalhamNaValidacao() =>
        Assert.Throws<InvalidOperationException>(() => new ReferenciasDidaticas { Avaliacao = -1 }.Validar());
}

/// <summary>HTTP: custos nas simulações e referências didáticas.</summary>
public class CustosApiTests : IClassFixture<Fabrica>
{
    private readonly Fabrica _f;
    public CustosApiTests(Fabrica f) { _f = f; }

    private static Dictionary<string, object?> Sim(object? custos = null, string tipo = "SAC")
    {
        var d = new Dictionary<string, object?> { ["valorImovel"] = 20000, ["valorEntrada"] = 8000, ["taxaJuros"] = 1, ["prazoFinanciamento"] = 2, ["tipoFinanciamento"] = tipo };
        if (custos != null) d["custos"] = custos;
        return d;
    }

    private Task<HttpResponseMessage> Post(string rota, object corpo) => _f.CreateClient().PostAsJsonAsync(rota, corpo);

    [Fact]
    public async Task Referencias_Anonimo_DevolvePadroesERotulo()
    {
        var r = await _f.CreateClient().GetAsync("/api/Referencias/custos");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var d = (await r.LerJson()).GetProperty("data");
        Assert.Equal(0.03m, d.GetProperty("mipPercentualMensal").GetDecimal());
        Assert.Equal(0.012m, d.GetProperty("dfiPercentualMensal").GetDecimal());
        Assert.Equal(25m, d.GetProperty("taxaAdministracaoMensal").GetDecimal());
        Assert.Equal(2m, d.GetProperty("itbiPercentual").GetDecimal());
        Assert.Equal(1.5m, d.GetProperty("registroPercentual").GetDecimal());
        Assert.Equal(3500m, d.GetProperty("avaliacao").GetDecimal());
        Assert.Equal("referência didática, confirme com seu banco", d.GetProperty("rotulo").GetString());
    }

    [Fact]
    public async Task SemObjetoCustos_RespostaSemCustos_ComportamentoAntigo()
    {
        var d = (await (await Post("/api/Simulacao", Sim())).LerJson()).GetProperty("data");
        Assert.Equal(JsonValueKind.Null, d.GetProperty("custos").ValueKind);
        var p = d.GetProperty("parcelas")[0];
        Assert.Equal(JsonValueKind.Null, p.GetProperty("seguroMip").ValueKind);
        Assert.Equal(JsonValueKind.Null, p.GetProperty("encargoTotal").ValueKind);
        Assert.Equal(6120m, p.GetProperty("valor").GetDecimal());
        Assert.False(p.TryGetProperty("valorExato", out _));   // detalhes internos nunca saem no JSON
    }

    [Fact]
    public async Task ReferenciaDidatica_PreencheOsPadroes_EBateComOCalculoAMao()
    {
        var d = (await (await Post("/api/Simulacao", Sim(new { usarReferenciaDidatica = true }))).LerJson()).GetProperty("data");
        var c = d.GetProperty("custos");
        Assert.True(c.GetProperty("referenciaDidatica").GetBoolean());
        Assert.Equal(12240.20m, c.GetProperty("totalPagoFinanciamento").GetDecimal());
        Assert.Equal(24440.20m, c.GetProperty("custoTotalOperacao").GetDecimal());
        Assert.Equal(12200m, c.GetProperty("entradaRealNecessaria").GetDecimal());
        Assert.Equal(4200m, c.GetProperty("custosIniciais").GetDecimal());
        Assert.True(c.GetProperty("cetMensal").GetDecimal() > 1m);
        var cetM = (double)c.GetProperty("cetMensal").GetDecimal() / 100;
        Assert.Equal((Math.Pow(1 + cetM, 12) - 1) * 100, (double)c.GetProperty("cetAnual").GetDecimal(), 4);
        var parcelas = d.GetProperty("parcelas");
        Assert.Equal(6151.00m, parcelas[0].GetProperty("encargoTotal").GetDecimal());
        Assert.Equal(1.80m, parcelas[1].GetProperty("seguroMip").GetDecimal());
        Assert.Equal(6060m, parcelas[1].GetProperty("valor").GetDecimal());       // a parcela em si não muda
        Assert.Equal(0m, parcelas[1].GetProperty("saldoAposPagamento").GetDecimal());
    }

    [Fact]
    public async Task CampoInformadoVale_AusenteUsaPadraoOuZero()
    {
        // informa só a avaliação; sem referência didática os outros ficam zerados
        var zeros = (await (await Post("/api/Simulacao", Sim(new { avaliacao = 1000 }))).LerJson()).GetProperty("data").GetProperty("custos");
        Assert.False(zeros.GetProperty("referenciaDidatica").GetBoolean());
        Assert.Equal(1000m, zeros.GetProperty("avaliacao").GetDecimal());
        Assert.Equal(0m, zeros.GetProperty("totalSeguroMip").GetDecimal());
        Assert.Equal(0m, zeros.GetProperty("itbi").GetDecimal());

        // com referência didática, o informado sobrescreve e o resto usa o padrão
        var misto = (await (await Post("/api/Simulacao", Sim(new { usarReferenciaDidatica = true, avaliacao = 1000 }))).LerJson()).GetProperty("data").GetProperty("custos");
        Assert.Equal(1000m, misto.GetProperty("avaliacao").GetDecimal());
        Assert.Equal(400m, misto.GetProperty("itbi").GetDecimal());
        Assert.True(misto.GetProperty("referenciaDidatica").GetBoolean());

        // tudo informado: nenhum padrão usado, então não é "referência didática"
        var todos = (await (await Post("/api/Simulacao", Sim(new
        {
            usarReferenciaDidatica = true, mipPercentualMensal = 0.04, dfiPercentualMensal = 0.01, taxaAdministracaoMensal = 20,
            itbiPercentual = 3, registroPercentual = 1, avaliacao = 2000
        }))).LerJson()).GetProperty("data").GetProperty("custos");
        Assert.False(todos.GetProperty("referenciaDidatica").GetBoolean());
        Assert.Equal(600m, todos.GetProperty("itbi").GetDecimal());
    }

    [Fact]
    public async Task ObjetoCustosVazio_ZeroCustos_CetIgualATaxa()
    {
        var c = (await (await Post("/api/Simulacao", Sim(new { }))).LerJson()).GetProperty("data").GetProperty("custos");
        Assert.Equal(0m, c.GetProperty("custosIniciais").GetDecimal());
        Assert.InRange(c.GetProperty("cetMensal").GetDecimal(), 0.99999999m, 1.00000001m);
    }

    [Theory]
    [InlineData("mipPercentualMensal", -0.01)]
    [InlineData("mipPercentualMensal", 5.01)]
    [InlineData("dfiPercentualMensal", 6)]
    [InlineData("taxaAdministracaoMensal", -1)]
    [InlineData("taxaAdministracaoMensal", 10001)]
    [InlineData("itbiPercentual", 10.01)]
    [InlineData("registroPercentual", -2)]
    [InlineData("avaliacao", 100001)]
    [InlineData("avaliacao", -5)]
    public async Task CustosAbsurdosOuNegativos_Retornam400(string campo, double valor)
    {
        var custos = new Dictionary<string, object?> { [campo] = valor };
        foreach (var rota in new[] { "/api/Simulacao", "/api/Simulacao/comparar" })
            await AssertEnvelopeDeErro(await Post(rota, Sim(custos)), 400);
    }

    [Fact]
    public async Task Comparar_ComCustos_TrazCustosNosDoisSistemas()
    {
        var corpo = new { valorImovel = 300000, valorEntrada = 60000, taxaJuros = 1, prazoFinanciamento = 120, custos = new { usarReferenciaDidatica = true } };
        var d = (await (await Post("/api/Simulacao/comparar", corpo)).LerJson()).GetProperty("data");
        foreach (var sistema in new[] { "sac", "price" })
        {
            var c = d.GetProperty(sistema).GetProperty("custos");
            Assert.True(c.GetProperty("cetAnual").GetDecimal() > 0);
            Assert.NotEqual(JsonValueKind.Null, d.GetProperty(sistema).GetProperty("parcelas")[0].GetProperty("encargoTotal").ValueKind);
        }
    }

    [Fact]
    public async Task Salvar_E_Detalhe_ReproduzemExatamenteOMesmoResultado_MesmoSeOsPadroesMudarem()
    {
        using var f = new Fabrica();
        var u = await f.Cadastrar();
        var c = f.Com(u.token);
        var criado = await (await c.PostAsJsonAsync("/api/Simulacao/salvar", Sim(new { usarReferenciaDidatica = true, avaliacao = 2000 }))).LerJson();
        var id = (await (await c.GetAsync("/api/Simulacao/historico")).LerJson()).GetProperty("data")[0].GetProperty("id").GetInt32();

        // os padrões mudam depois de salvar
        var referencias = f.Services.GetRequiredService<ReferenciasDidaticas>();
        referencias.MipPercentualMensal = 1m; referencias.ItbiPercentual = 5m; referencias.TaxaAdministracaoMensal = 999m;

        var detalhe = await (await c.GetAsync($"/api/Simulacao/{id}")).LerJson();
        Assert.Equal(criado.GetProperty("data").GetRawText(), detalhe.GetProperty("data").GetRawText());
        Assert.Equal(400m, detalhe.GetProperty("data").GetProperty("custos").GetProperty("itbi").GetDecimal());   // 2% do imóvel, não 5%
    }
}
