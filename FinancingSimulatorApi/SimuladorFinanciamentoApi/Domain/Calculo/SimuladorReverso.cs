namespace SimuladorFinanciamentoApi.Domain.Calculo
{
    public sealed record ResultadoReverso(decimal ValorFinanciavel, decimal ImovelMaximo, bool LimitadoAoTeto);

    /// <summary>
    /// "Quanto posso comprar?": inverte o cálculo da parcela. Fórmulas com i = taxa mensal em fração.
    /// Price: financiável = P * (1 - (1 + i)^-n) / i. SAC (a primeira parcela é a maior): financiável = P / (1/n + i).
    /// </summary>
    public static class SimuladorReverso
    {
        /// <summary>Mesmo teto de valor do imóvel aceito nas simulações (LimitesSimulacao.ValorImovelMaximo).</summary>
        public const decimal ValorImovelTeto = 100_000_000m;

        public static decimal FinanciavelPrice(decimal parcelaMaxima, decimal taxaMensal, int prazoMeses)
        {
            var fatorDesconto = 1m / MatematicaFinanceira.Potencia(1m + taxaMensal, prazoMeses);
            return parcelaMaxima * (1m - fatorDesconto) / taxaMensal;
        }

        public static decimal FinanciavelSac(decimal parcelaMaxima, decimal taxaMensal, int prazoMeses) =>
            parcelaMaxima / (1m / prazoMeses + taxaMensal);

        public static ResultadoReverso Calcular(TipoFinanciamento tipo, decimal parcelaMaxima, decimal taxaMensal, int prazoMeses, decimal valorEntrada)
        {
            var financiavel = tipo == TipoFinanciamento.Sac
                ? FinanciavelSac(parcelaMaxima, taxaMensal, prazoMeses)
                : FinanciavelPrice(parcelaMaxima, taxaMensal, prazoMeses);

            financiavel = MatematicaFinanceira.TruncarCentavos(financiavel);
            var imovel = financiavel + valorEntrada;
            return imovel > ValorImovelTeto
                ? new ResultadoReverso(ValorImovelTeto - valorEntrada, ValorImovelTeto, true)
                : new ResultadoReverso(financiavel, imovel, false);
        }
    }
}
