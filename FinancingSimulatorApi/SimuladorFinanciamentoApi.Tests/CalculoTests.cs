using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Calculo;
using Xunit;

public class CalculoTests
{
    private static int Escala(decimal d) => (decimal.GetBits(d)[3] >> 16) & 0xFF;

    private static List<Parcela> Calcular(ISistemaAmortizacao sistema, double principal, double taxaPercentualMensal, int prazo) =>
        sistema.CalcularParcelas((decimal)principal, (decimal)taxaPercentualMensal, prazo);

    private static void AssertInvariantes(List<Parcela> p, decimal principal, int prazo)
    {
        Assert.Equal(prazo, p.Count);
        Assert.Equal(principal, p.Sum(x => x.Amortizacao));                // totais fecham exatamente
        Assert.Equal(0m, p[^1].SaldoDevedor - p[^1].Amortizacao);           // saldo final exatamente zero
        Assert.All(p, x =>
        {
            Assert.True(Escala(x.Valor) <= 2 && Escala(x.Juros) <= 2 && Escala(x.Amortizacao) <= 2 && Escala(x.SaldoDevedor) <= 2);
            Assert.True(x.Valor >= 0 && x.Amortizacao >= 0);
            Assert.Equal(x.Valor, x.Juros + x.Amortizacao);
        });
    }

    [Theory]
    [InlineData(200000, 0.01, 360)]
    [InlineData(350000, 0.0085, 420)]
    [InlineData(80000, 0.012, 12)]
    [InlineData(1000000, 0.015, 240)]
    public void Price_Invariantes(double principal, double taxa, int prazo) =>
        AssertInvariantes(Calcular(new PriceCalculator(), principal, taxa, prazo), (decimal)principal, prazo);

    [Theory]
    [InlineData(200000, 0.01, 360)]
    [InlineData(350000, 0.0085, 420)]
    [InlineData(80000, 0.012, 12)]
    [InlineData(100000, 0.01, 7)]   // prazo que nao divide o principal
    public void Sac_Invariantes(double principal, double taxa, int prazo) =>
        AssertInvariantes(Calcular(new SacCalculator(), principal, taxa, prazo), (decimal)principal, prazo);

    [Fact]
    public void Price_ComparaComFormulaIndependente()
    {
        // PMT = PV*i/(1-(1+i)^-n) calculado em double puro; a parcela do servico e arredondada a centavos.
        double pv = 200000, i = 0.01; int n = 360;
        double pmt = pv * i / (1 - Math.Pow(1 + i, -n));
        var p = new PriceCalculator().CalcularParcelas((decimal)pv, (decimal)i, n);
        Assert.True(Math.Abs((double)p[0].Valor - pmt) < 0.01, $"ref={pmt} servico={p[0].Valor}");
        Assert.Equal(2057.23m, p[0].Valor);
    }

    [Fact]
    public void Sac_ComparaComFormulaIndependente()
    {
        // 1a parcela = PV/n + PV*i ; ultima = PV/n * (1 + i)
        var p = new SacCalculator().CalcularParcelas(120000m, 0.01m, 12);
        Assert.Equal(10000m + 1200m, p[0].Valor);
        Assert.Equal(10000m * 1.01m, p[^1].Valor);
    }

    [Fact]
    public void Sac_AmortizacaoConstante_E_ParcelaDecrescente()
    {
        var p = new SacCalculator().CalcularParcelas(120000m, 0.01m, 12);
        Assert.All(p, x => Assert.Equal(10000m, x.Amortizacao));
        Assert.True(p[0].Valor > p[^1].Valor);
    }

    [Fact]
    public void Price_ParcelaFixa_ComTolerancia_DeCentavos()
    {
        // PMT exato = 2057,2251...; cada parcela difere menos de R$ 0,02 (juros e amortizacao arredondados), inclusive a ultima.
        var p = new PriceCalculator().CalcularParcelas(200000m, 0.01m, 360);
        Assert.All(p, x => Assert.True(Math.Abs(x.Valor - 2057.2251m) < 0.02m, $"parcela {x.Numero} = {x.Valor}"));
    }

    [Fact]
    public void SaldoDevedor_E_SaldoDeAbertura()
    {
        var p = new SacCalculator().CalcularParcelas(120000m, 0.01m, 12);
        Assert.Equal(120000m, p[0].SaldoDevedor);
    }

    [Theory]
    [InlineData(0.5, 0.5, 1)]
    [InlineData(1.005, 1.01, 0)]   // 0,005 sobe (AwayFromZero)
    [InlineData(1.004, 1.00, 0)]
    public void Arredondar_AwayFromZero(double entrada, double esperado, int _) =>
        Assert.Equal((decimal)esperado, MatematicaFinanceira.Arredondar((decimal)entrada));

    // Casos de borda: taxa minima, prazo 1 e 420, entrada zero e entrada quase igual ao imovel.
    [Theory]
    [InlineData(100000, 0.0001, 360)]   // taxa minima 0,0001 (= 0,01% a.m. em fracao 0,0001)
    [InlineData(100000, 0.01, 1)]       // prazo 1
    [InlineData(100000, 0.01, 420)]     // prazo maximo
    [InlineData(100000, 0.15, 420)]     // taxa maxima 15% a.m. (fracao 0,15) por 420 meses
    [InlineData(100000000, 0.15, 420)]  // valor maximo com taxa e prazo maximos: nao pode estourar decimal
    [InlineData(100000, 0.01, 12)]      // entrada zero (financia tudo)
    [InlineData(1, 0.01, 12)]           // entrada quase igual ao valor do imovel (financia R$ 1)
    public void Sac_E_Price_Bordas(double principal, double taxa, int prazo)
    {
        AssertInvariantes(Calcular(new SacCalculator(), principal, taxa, prazo), (decimal)principal, prazo);
        AssertInvariantes(Calcular(new PriceCalculator(), principal, taxa, prazo), (decimal)principal, prazo);
    }
}
