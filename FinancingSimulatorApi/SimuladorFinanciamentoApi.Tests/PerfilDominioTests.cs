using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Calculo;
using SimuladorFinanciamentoApi.Domain.Perfil;
using Xunit;

public class PerfilDominioTests
{
    private static AvaliadorPerfil Avaliador(ConfiguracaoPerfilFinanceiro? cfg = null) =>
        new(cfg ?? new ConfiguracaoPerfilFinanceiro(), [new SacCalculator(), new PriceCalculator()]);

    private static DadosPerfil Perfil(decimal bruta = 10000, decimal liquida = 10000, decimal despesas = 0, decimal dividas = 0,
        int servico = 24, int registro = 36, decimal adicional = 0, decimal reserva = 0, ObjetivoFinanciamento? objetivo = null) =>
        new(bruta, liquida, despesas, dividas, servico, registro, adicional, reserva, objetivo);

    private static decimal Pontos(AnalisePerfil a, string chave) => a.Componentes.Single(c => c.Chave == chave).Pontos;

    // ---- Componentes nos valores de fronteira

    [Theory]
    [InlineData(4000, 35.0)]    // 40% de comprometimento: nota máxima
    [InlineData(3000, 35.0)]    // abaixo do ideal
    [InlineData(6000, 17.5)]    // 60%: metade
    [InlineData(8000, 0.0)]     // 80%: zero
    [InlineData(9000, 0.0)]     // acima: zero
    public void Comprometimento_Fronteiras(double despesas, double esperado) =>
        Assert.Equal((decimal)esperado, Pontos(Avaliador().Avaliar(Perfil(despesas: (decimal)despesas)), "comprometimento"));

    [Theory]
    [InlineData(1000, 20.0)]    // 10% da renda bruta: máxima
    [InlineData(0, 20.0)]
    [InlineData(2000, 10.0)]    // 20%
    [InlineData(3000, 0.0)]     // 30%: zero
    [InlineData(4000, 0.0)]
    public void Endividamento_Fronteiras(double dividas, double esperado) =>
        Assert.Equal((decimal)esperado, Pontos(Avaliador().Avaliar(Perfil(dividas: (decimal)dividas)), "endividamento"));

    [Theory]
    [InlineData(24, 36, 25.0)]
    [InlineData(48, 72, 25.0)]   // acima do ideal não passa do máximo
    [InlineData(0, 0, 0.0)]
    [InlineData(12, 36, 18.8)]   // (0,5 + 1) / 2 * 25 = 18,75, arredondado para 18,8
    [InlineData(24, 18, 18.8)]
    public void Estabilidade_Fronteiras(int servico, int registro, double esperado) =>
        Assert.Equal((decimal)esperado, Pontos(Avaliador().Avaliar(Perfil(servico: servico, registro: registro)), "estabilidade"));

    [Theory]
    [InlineData(24000, 20.0)]    // 6 meses de cobertura (despesas 4000): máxima
    [InlineData(48000, 20.0)]
    [InlineData(12000, 10.0)]    // 3 meses
    [InlineData(0, 0.0)]
    public void Reserva_Fronteiras(double reserva, double esperado) =>
        Assert.Equal((decimal)esperado, Pontos(Avaliador().Avaliar(Perfil(despesas: 4000, reserva: (decimal)reserva)), "reserva"));

    [Fact]
    public void SemGastosFixos_ReservaPositivaVaiAoMaximo_ReservaZeroValeZero()
    {
        Assert.Equal(20m, Pontos(Avaliador().Avaliar(Perfil(reserva: 1)), "reserva"));
        Assert.Equal(0m, Pontos(Avaliador().Avaliar(Perfil(reserva: 0)), "reserva"));
    }

    [Fact]
    public void PerfilPerfeito_Score100_Verde_ComAviso()
    {
        var a = Avaliador().Avaliar(Perfil(despesas: 3000, reserva: 30000));
        Assert.Equal(100, a.Score);
        Assert.Equal("verde", a.Semaforo);
        Assert.Equal("Análise educacional baseada em regras simples. Não é aprovação de crédito e não substitui a análise de um banco.", a.Aviso);
        Assert.Equal(100m, a.Componentes.Sum(c => c.Pontos));
        Assert.Null(a.Recomendacao);
        Assert.Null(a.PlanoAjuste);
    }

    // ---- Semáforo nos limites

    // renda 10000 (bruta e líquida); despesas 5000 + dívidas 3000 zera comprometimento (80%) e endividamento (30%).
    private static AnalisePerfil SoEstabilidadeEReserva(decimal meses) =>
        Avaliador().Avaliar(Perfil(despesas: 5000, dividas: 3000, reserva: meses * 8000));

    [Theory]
    [InlineData(4.5, 40, "amarelo")]     // 25 + 15 = 40 exato
    [InlineData(4.3, 39, "vermelho")]    // 39,33 arredonda para 39
    [InlineData(6, 45, "amarelo")]
    public void Semaforo_LimiteInferiorDoAmarelo(double meses, int scoreEsperado, string semaforo)
    {
        var a = SoEstabilidadeEReserva((decimal)meses);
        Assert.Equal(scoreEsperado, a.Score);
        Assert.Equal(semaforo, a.Semaforo);
    }

    // comprometimento no ideal (40%, 35 pts) + estabilidade (25) + endividamento zero (30%) + reserva variável
    [Theory]
    [InlineData(3.0, 70, "verde")]       // 35 + 0 + 25 + 10 = 70 exato
    [InlineData(2.82, 69, "amarelo")]    // 69,4 arredonda para 69
    public void Semaforo_LimiteInferiorDoVerde(double meses, int scoreEsperado, string semaforo)
    {
        var a = Avaliador().Avaliar(Perfil(despesas: 1000, dividas: 3000, reserva: (decimal)meses * 4000));
        Assert.Equal(scoreEsperado, a.Score);
        Assert.Equal(semaforo, a.Semaforo);
    }

    // ---- Limites de parcela

    [Fact]
    public void Limites_BancoESaudavel_ComDividas()
    {
        // banco: 30% de 10000 - 500 = 2500. saudável: 50% de (8000 - 3000 - 500) = 2250.
        var a = Avaliador().Avaliar(Perfil(bruta: 10000, liquida: 8000, despesas: 3000, dividas: 500));
        Assert.Equal(4500m, a.RendaLivre);
        Assert.Equal(2500m, a.LimiteBanco);
        Assert.Equal(2250m, a.LimiteSaudavel);
        Assert.Equal(2250m, a.ParcelaMaximaRecomendada);
    }

    [Fact]
    public void RendaAdicional_SomaNasDuasRendas()
    {
        var a = Avaliador().Avaliar(Perfil(bruta: 5000, liquida: 4000, adicional: 1000, despesas: 2000));
        Assert.Equal(6000m, a.RendaBrutaTotal);
        Assert.Equal(5000m, a.RendaLiquidaTotal);
        Assert.Equal(3000m, a.RendaLivre);
        Assert.Equal(1800m, a.LimiteBanco);
        Assert.Equal(1500m, a.LimiteSaudavel);
    }

    [Fact]
    public void RendaLivreNegativa_LimiteSaudavelZero_E_SemaforoVermelho_MesmoComOutrasNotasBoas()
    {
        var a = Avaliador().Avaliar(Perfil(bruta: 5000, liquida: 5000, despesas: 6000, servico: 60, registro: 60, reserva: 1_000_000));
        Assert.Equal(-1000m, a.RendaLivre);
        Assert.Equal(0m, a.LimiteSaudavel);
        Assert.Equal(0m, a.ParcelaMaximaRecomendada);
        Assert.Equal("vermelho", a.Semaforo);
        Assert.Contains(a.PontosAtencao, p => p.Contains("superam sua renda líquida em R$ 1.000,00"));
        Assert.Contains(a.PontosAtencao, p => p.Contains("não há folga"));
    }

    [Fact]
    public void Dividas_AcimaDe30PorCento_ZeramLimiteDoBanco()
    {
        var a = Avaliador().Avaliar(Perfil(bruta: 10000, liquida: 9000, dividas: 3500));
        Assert.Equal(0m, a.LimiteBanco);
        Assert.Equal(0m, a.ParcelaMaximaRecomendada);
    }

    // ---- Monotonicidade (varredura determinística)

    [Fact]
    public void AumentarRenda_NuncaReduzParcelaMaxima_AumentarDivida_NuncaAumenta()
    {
        var rnd = new Random(2026);
        var av = Avaliador();
        for (int i = 0; i < 300; i++)
        {
            var bruta = rnd.Next(1000, 40000); var liquida = (int)(bruta * (0.6 + rnd.NextDouble() * 0.3));
            var despesas = rnd.Next(0, liquida); var dividas = rnd.Next(0, 4000);
            var baseP = Perfil(bruta, liquida, despesas, dividas, rnd.Next(0, 60), rnd.Next(0, 80), reserva: rnd.Next(0, 50000));
            var parcela = av.Avaliar(baseP).ParcelaMaximaRecomendada;

            var delta = rnd.Next(1, 5000);
            Assert.True(av.Avaliar(baseP with { RendaBruta = baseP.RendaBruta + delta, RendaLiquida = baseP.RendaLiquida + delta }).ParcelaMaximaRecomendada >= parcela);
            Assert.True(av.Avaliar(baseP with { RendaAdicional = baseP.RendaAdicional + delta }).ParcelaMaximaRecomendada >= parcela);
            Assert.True(av.Avaliar(baseP with { ParcelasDividas = baseP.ParcelasDividas + delta }).ParcelaMaximaRecomendada <= parcela);
            Assert.True(av.Avaliar(baseP with { DespesasFixas = baseP.DespesasFixas + delta }).ParcelaMaximaRecomendada <= parcela);
        }
    }

    // ---- Objetivo: recomendação e plano de ajuste

    // banco: 30% de 8000 = 2400. saudável: 50% de (7000 - 2400) = 2300. Parcela máxima 2300.
    private static DadosPerfil ComParcelaMaxima2300(ObjetivoFinanciamento? objetivo, decimal reserva = 0) =>
        Perfil(bruta: 8000, liquida: 7000, despesas: 2400, objetivo: objetivo, reserva: reserva);

    [Fact]
    public void Recomenda_SAC_QuandoASacCabe()
    {
        // financiado 100.000, 1%, 360: SAC 1ª = 277,78 + 1000 = 1277,78 (cabe em 2300)
        var a = Avaliador().Avaliar(ComParcelaMaxima2300(new ObjetivoFinanciamento(120000, 20000, 1, 360)));
        Assert.Equal(2300m, a.ParcelaMaximaRecomendada);
        Assert.Equal("SAC", a.Recomendacao!.Sistema);
        Assert.True(a.Recomendacao.CabeSac && a.Recomendacao.CabePrice);
        Assert.Contains("menor total de juros", a.Recomendacao.Justificativa);
        Assert.Null(a.PlanoAjuste);
    }

    [Fact]
    public void Recomenda_Price_QuandoSoOPriceCabe()
    {
        // financiado 200.000, 1%, 360: SAC 1ª = 2555,56 (não cabe), Price 2057,23 (cabe)
        var a = Avaliador().Avaliar(ComParcelaMaxima2300(new ObjetivoFinanciamento(250000, 50000, 1, 360)));
        Assert.Equal("Price", a.Recomendacao!.Sistema);
        Assert.False(a.Recomendacao.CabeSac);
        Assert.True(a.Recomendacao.CabePrice);
        Assert.Equal(2555.56m, a.Recomendacao.PrimeiraParcelaSac);
        Assert.Equal(2057.23m, a.Recomendacao.PrimeiraParcelaPrice);
        Assert.Contains("R$ 2.555,56", a.Recomendacao.Justificativa);
        Assert.Contains("paga mais juros", a.Recomendacao.Justificativa);
        Assert.Null(a.PlanoAjuste);
    }

    [Fact]
    public void NenhumCabe_DevolvePlano_QueDeFatoFazOFinanciamentoCaber()
    {
        var obj = new ObjetivoFinanciamento(320000, 100000, 1, 240);   // financiado 220.000; Price 1ª = 2422,6 (não cabe em 2300)
        var a = Avaliador().Avaliar(ComParcelaMaxima2300(obj, reserva: 0));
        Assert.Equal("Nenhum", a.Recomendacao!.Sistema);
        var plano = a.PlanoAjuste!;
        var max = a.ParcelaMaximaRecomendada;
        var price = new PriceCalculator();

        decimal Primeira(decimal financiado, int prazo) => price.CalcularParcelas(financiado, 0.01m, prazo)[0].Valor;
        var financiado = 220000m;

        // entrada adicional: com ela cabe; com R$ 1 a menos de entrada, não cabe (a margem de arredondamento da parcela é menor que isso)
        Assert.True(Primeira(financiado - plano.EntradaAdicionalNecessaria, 240) <= max);
        Assert.True(Primeira(financiado - plano.EntradaAdicionalNecessaria + 1m, 240) > max);

        // prazo: com ele cabe; com um mês a menos, não cabe
        Assert.NotNull(plano.PrazoQueCabeMeses);
        var n = plano.PrazoQueCabeMeses!.Value;
        Assert.InRange(n, 241, 420);
        Assert.True(Primeira(financiado, n) <= max);
        Assert.True(Primeira(financiado, n - 1) > max);

        // imóvel máximo com a mesma entrada: cabe; R$ 1 a mais de imóvel, não
        var financiavel = plano.ValorMaximoImovelMesmaEntrada - 100000m;
        Assert.True(Primeira(financiavel, 240) <= max);
        Assert.True(Primeira(financiavel + 1m, 240) > max);

        Assert.False(plano.ReservaCobreEntradaAdicional);
        Assert.Equal("Price", plano.SistemaReferencia);
        Assert.Contains("não cobre", plano.Resumo);
    }

    [Fact]
    public void Plano_ReservaQueCobreAEntradaAdicional()
    {
        var obj = new ObjetivoFinanciamento(320000, 100000, 1, 240);
        var plano = Avaliador().Avaliar(ComParcelaMaxima2300(obj, reserva: 500000)).PlanoAjuste!;
        Assert.True(plano.ReservaCobreEntradaAdicional);
        Assert.Contains("cobre a entrada adicional", plano.Resumo);
    }

    [Fact]
    public void Plano_PrazoNuloQuandoNemOMaximoBasta_E_ParcelaMaximaZero()
    {
        // parcela máxima zero (renda livre negativa): nenhum prazo resolve; a entrada adicional é o financiado todo
        var obj = new ObjetivoFinanciamento(200000, 50000, 1, 240);
        var a = Avaliador().Avaliar(Perfil(bruta: 3000, liquida: 3000, despesas: 3500, objetivo: obj));
        Assert.Equal(0m, a.ParcelaMaximaRecomendada);
        Assert.Null(a.PlanoAjuste!.PrazoQueCabeMeses);
        Assert.Equal(150000m, a.PlanoAjuste.EntradaAdicionalNecessaria);
        Assert.Equal(50000m, a.PlanoAjuste.ValorMaximoImovelMesmaEntrada);
    }

    // ---- Configuração

    [Fact]
    public void Configuracao_PesosQueNaoSomam100_FalhamNaInicializacao()
    {
        var cfg = new ConfiguracaoPerfilFinanceiro { PesoReserva = 25 };
        Assert.Throws<InvalidOperationException>(() => Avaliador(cfg));
    }

    [Fact]
    public void Configuracao_AlteraOResultado_SemMudarCodigo()
    {
        var cfg = new ConfiguracaoPerfilFinanceiro { PercentualRendaLimiteBanco = 0.20m };
        Assert.Equal(2000m, Avaliador(cfg).Avaliar(Perfil(bruta: 10000, liquida: 10000)).LimiteBanco);
    }

    [Fact]
    public void TetoDoImovel_IgualAoLimiteDasSimulacoes() =>
        Assert.Equal(SimuladorReverso.ValorImovelTeto, decimal.Parse(SimuladorFinanciamentoApi.Configuration.LimitesSimulacao.ValorImovelMaximo));
}
