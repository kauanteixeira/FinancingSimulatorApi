using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Calculo;
using Xunit;
using static ApiHelpers;

/// <summary>Domínio: ComparadorSistemas e o campo saldoAposPagamento.</summary>
public class ComparadorSistemasTests
{
    private static (List<Parcela> sac, List<Parcela> price) Calcular(decimal valor, decimal taxaMensal, int prazo) =>
        (new SacCalculator().CalcularParcelas(valor, taxaMensal, prazo), new PriceCalculator().CalcularParcelas(valor, taxaMensal, prazo));

    [Fact]
    public void CasoCalculadoAMao_12000_1Porcento_2Meses()
    {
        // SAC: amortização 6000. Parcelas 6000+120 = 6120 e 6000+60 = 6060. Total 12180, juros 180.
        // Price: PMT = 12000*0,01*1,01^2 / (1,01^2 - 1) = 6090,149... Parcelas 6090,15 e 6090,15 (juros 120,00 e 60,30). Total 12180,30.
        // Mês 1: SAC (6120) > Price (6090,15). Mês 2: SAC (6060) < Price. Cruzamento no mês 2.
        var (sac, price) = Calcular(12000m, 0.01m, 2);
        var r = ComparadorSistemas.Comparar(sac, price);

        Assert.Equal(12180.00m, r.TotalPagoSac);
        Assert.Equal(12180.30m, r.TotalPagoPrice);
        Assert.Equal(180.00m, r.TotalJurosSac);
        Assert.Equal(180.30m, r.TotalJurosPrice);
        Assert.Equal(0.30m, r.DiferencaTotalPago);
        Assert.Equal(0.30m, r.DiferencaJuros);
        Assert.Equal(6120.00m, r.PrimeiraParcelaSac);
        Assert.Equal(6090.15m, r.PrimeiraParcelaPrice);
        Assert.Equal(6060.00m, r.UltimaParcelaSac);
        Assert.Equal(6090.15m, r.UltimaParcelaPrice);
        Assert.Equal(2, r.MesCruzamento);
        Assert.Equal("SAC", r.SistemaMenorCustoTotal);
        Assert.Equal("Price", r.SistemaMenorParcelaInicial);
    }

    [Theory]
    [InlineData(200000, 0.01, 360)]
    [InlineData(350000, 0.0085, 420)]
    [InlineData(80000, 0.015, 12)]
    [InlineData(100000, 0.15, 24)]
    [InlineData(100000000, 0.0001, 2)]   // taxa mínima: com valor baixo a diferença some no arredondamento de centavos
    public void Sac_TemMenosJurosQuePrice_ParcelaSacDecresce_PriceConstante(double valor, double taxa, int prazo)
    {
        var (sac, price) = Calcular((decimal)valor, (decimal)taxa, prazo);
        var r = ComparadorSistemas.Comparar(sac, price);

        Assert.True(r.TotalJurosSac < r.TotalJurosPrice);
        Assert.Equal("SAC", r.SistemaMenorCustoTotal);
        Assert.Equal("Price", r.SistemaMenorParcelaInicial);
        for (int i = 1; i < sac.Count; i++) Assert.True(sac[i].Valor <= sac[i - 1].Valor);
        // Price constante, exceto diferença de centavos por arredondamento
        Assert.All(price, p => Assert.True(Math.Abs(p.Valor - price[0].Valor) <= 0.03m));
        Assert.NotNull(r.MesCruzamento);
        var m = r.MesCruzamento!.Value;
        Assert.True(sac[m - 1].Valor < price[m - 1].Valor);
        if (m > 1) Assert.True(sac[m - 2].Valor >= price[m - 2].Valor);   // e é o primeiro mês em que isso acontece
    }

    [Fact]
    public void PrazoDeUmMes_NaoHaCruzamento_E_SistemasEmpatam()
    {
        var (sac, price) = Calcular(10000m, 0.01m, 1);
        var r = ComparadorSistemas.Comparar(sac, price);
        Assert.Null(r.MesCruzamento);
        Assert.Equal("Empate", r.SistemaMenorCustoTotal);
        Assert.Equal("Empate", r.SistemaMenorParcelaInicial);
        Assert.Equal(0m, r.DiferencaTotalPago);
    }

    [Theory]
    [InlineData(200000, 0.01, 360)]
    [InlineData(1, 0.01, 12)]
    [InlineData(100000000, 0.15, 420)]
    public void SaldoAposPagamento_UltimoEhZero_E_BateComProximoSaldoDeAbertura(double valor, double taxa, int prazo)
    {
        foreach (var parcelas in new[] { new SacCalculator().CalcularParcelas((decimal)valor, (decimal)taxa, prazo), new PriceCalculator().CalcularParcelas((decimal)valor, (decimal)taxa, prazo) })
        {
            Assert.Equal(0m, parcelas[^1].SaldoAposPagamento);
            for (int i = 0; i < parcelas.Count - 1; i++)
                Assert.Equal(parcelas[i].SaldoAposPagamento, parcelas[i + 1].SaldoDevedor);
            Assert.All(parcelas, p => Assert.Equal(p.SaldoDevedor - p.Amortizacao, p.SaldoAposPagamento));
        }
    }
}

public class FabricaRateLimitComparacao : Fabrica { protected override bool LimitesAltos => false; }

/// <summary>HTTP: POST /api/Simulacao/comparar e persistência dos parâmetros.</summary>
public class ComparacaoApiTests : IClassFixture<Fabrica>
{
    private readonly Fabrica _f;
    public ComparacaoApiTests(Fabrica f) { _f = f; }

    private static object Corpo(decimal imovel = 300000, decimal entrada = 60000, decimal taxa = 1, int prazo = 120) =>
        new { valorImovel = imovel, valorEntrada = entrada, taxaJuros = taxa, prazoFinanciamento = prazo };

    [Fact]
    public async Task Comparar_Anonimo_DevolveSacPriceEResumo_NoEnvelope()
    {
        var r = await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/comparar", Corpo());
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.LerJson();
        Assert.True(j.GetProperty("success").GetBoolean());
        var d = j.GetProperty("data");
        Assert.Equal(120, d.GetProperty("sac").GetProperty("parcelas").GetArrayLength());
        Assert.Equal(120, d.GetProperty("price").GetProperty("parcelas").GetArrayLength());
        var resumo = d.GetProperty("resumo");
        foreach (var campo in new[] { "totalPagoSac", "totalPagoPrice", "totalJurosSac", "totalJurosPrice", "diferencaTotalPago", "diferencaJuros",
                     "primeiraParcelaSac", "primeiraParcelaPrice", "ultimaParcelaSac", "ultimaParcelaPrice", "mesCruzamento", "sistemaMenorCustoTotal", "sistemaMenorParcelaInicial" })
            Assert.True(resumo.TryGetProperty(campo, out _), campo);
        Assert.Equal("SAC", resumo.GetProperty("sistemaMenorCustoTotal").GetString());
        Assert.Equal("Price", resumo.GetProperty("sistemaMenorParcelaInicial").GetString());
        // a primeira parcela do resumo é a da lista, e o último saldo após pagamento é zero
        Assert.Equal(resumo.GetProperty("primeiraParcelaSac").GetDecimal(), d.GetProperty("sac").GetProperty("parcelas")[0].GetProperty("valor").GetDecimal());
        Assert.Equal(0m, d.GetProperty("price").GetProperty("parcelas")[119].GetProperty("saldoAposPagamento").GetDecimal());
    }

    [Fact]
    public async Task Comparar_PrazoUmMes_CruzamentoNulo()
    {
        var d = (await (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/comparar", Corpo(prazo: 1))).LerJson()).GetProperty("data");
        Assert.Equal(JsonValueKind.Null, d.GetProperty("resumo").GetProperty("mesCruzamento").ValueKind);
        Assert.Equal("Empate", d.GetProperty("resumo").GetProperty("sistemaMenorCustoTotal").GetString());
    }

    [Theory]
    [InlineData(0, 0, 1, 12)]            // imóvel abaixo do mínimo
    [InlineData(100_000_001, 0, 1, 12)]  // acima do teto
    [InlineData(100000, 100000, 1, 12)]  // entrada igual ao imóvel
    [InlineData(100000, 200000, 1, 12)]  // entrada maior
    [InlineData(100000, -1, 1, 12)]
    [InlineData(100000, 0, 0.009, 12)]
    [InlineData(100000, 0, 15.01, 12)]
    [InlineData(100000, 0, 1, 0)]
    [InlineData(100000, 0, 1, 421)]
    public async Task Comparar_EntradasInvalidas_Retornam400NoEnvelope(decimal imovel, decimal entrada, decimal taxa, int prazo)
    {
        await AssertEnvelopeDeErro(await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/comparar", Corpo(imovel, entrada, taxa, prazo)), 400);
    }

    [Fact]
    public async Task Comparar_NosLimites_Funciona()
    {
        Assert.Equal(HttpStatusCode.OK, (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/comparar", Corpo(100_000_000, 0, 15, 420))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _f.CreateClient().PostAsJsonAsync("/api/Simulacao/comparar", Corpo(1, 0, 0.01m, 1))).StatusCode);
    }

    [Fact]
    public async Task Comparar_DivideORateLimitDaSimulacaoAnonima()
    {
        using var f = new FabricaRateLimitComparacao();
        var c = f.CreateClient();
        for (int i = 0; i < 15; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/Simulacao", new { valorImovel = 100000, valorEntrada = 0, taxaJuros = 1, prazoFinanciamento = 12, tipoFinanciamento = "SAC" })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/Simulacao/comparar", Corpo())).StatusCode);
        }
        await AssertEnvelopeDeErro(await c.PostAsJsonAsync("/api/Simulacao/comparar", Corpo()), 429);
    }

    // ---- ParametrosJson e VersaoCalculo
    [Fact]
    public async Task Salvar_GuardaParametrosJsonEVersao2_E_DetalheReproduzOResultado()
    {
        var u = await _f.Cadastrar();
        var c = _f.Com(u.token);
        var criado = await (await c.PostAsJsonAsync("/api/Simulacao/salvar", new { valorImovel = 300000, valorEntrada = 60000, taxaJuros = 1.25, prazoFinanciamento = 120, tipoFinanciamento = "price" })).LerJson();
        var id = (await (await c.GetAsync("/api/Simulacao/historico")).LerJson()).GetProperty("data")[0].GetProperty("id").GetInt32();

        using (var scope = _f.Services.CreateScope())
        {
            var sim = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Simulacoes.AsNoTracking().SingleAsync(s => s.Id == id);
            Assert.Equal(VersoesCalculo.Atual, sim.VersaoCalculo);
            var p = ParametrosSimulacao.Desserializar(sim.ParametrosJson)!;
            Assert.Equal(("PRICE", 1.25m, 120, 300000m), (p.Sistema, p.TaxaJuros, p.PrazoMeses, p.ValorImovel));
        }

        var detalhe = await (await c.GetAsync($"/api/Simulacao/{id}")).LerJson();
        Assert.Equal(criado.GetProperty("data").GetRawText(), detalhe.GetProperty("data").GetRawText());
    }

    [Fact]
    public async Task SimulacaoAntiga_SemParametrosJson_ContinuaFuncionando()
    {
        var u = await _f.Cadastrar();
        int id;
        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var sim = new Simulacao { ValorImovel = 200000, ValorEntrada = 40000, PrazoMeses = 60, TaxaJuros = 0.9m, SistemaAmortizacao = "SAC", UsuarioId = u.id };
            db.Simulacoes.Add(sim);
            await db.SaveChangesAsync();
            Assert.Null(sim.ParametrosJson);
            Assert.Equal(VersoesCalculo.Legado, sim.VersaoCalculo);
            id = sim.Id;
        }
        var r = await _f.Com(u.token).GetAsync($"/api/Simulacao/{id}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(60, (await r.LerJson()).GetProperty("data").GetProperty("parcelas").GetArrayLength());
    }
}
