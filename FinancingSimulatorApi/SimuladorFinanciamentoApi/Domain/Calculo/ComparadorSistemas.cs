namespace SimuladorFinanciamentoApi.Domain.Calculo
{
    /// <summary>
    /// Resumo da comparação SAC x Price. Diferenças são Price menos SAC: valor positivo significa que o Price custa mais.
    /// </summary>
    public sealed record ResumoComparacao(
        decimal TotalPagoSac,
        decimal TotalPagoPrice,
        decimal TotalJurosSac,
        decimal TotalJurosPrice,
        decimal DiferencaTotalPago,
        decimal DiferencaJuros,
        decimal PrimeiraParcelaSac,
        decimal PrimeiraParcelaPrice,
        decimal UltimaParcelaSac,
        decimal UltimaParcelaPrice,
        int? MesCruzamento,
        string SistemaMenorCustoTotal,
        string SistemaMenorParcelaInicial);

    /// <summary>Compara dois cronogramas já calculados. Classe pura: sem EF, sem HTTP.</summary>
    public static class ComparadorSistemas
    {
        public const string Sac = "SAC";
        public const string Price = "Price";
        public const string Empate = "Empate";

        public static ResumoComparacao Comparar(IReadOnlyList<Parcela> sac, IReadOnlyList<Parcela> price)
        {
            var totalSac = sac.Sum(p => p.Valor);
            var totalPrice = price.Sum(p => p.Valor);
            var jurosSac = sac.Sum(p => p.Juros);
            var jurosPrice = price.Sum(p => p.Juros);

            return new ResumoComparacao(
                totalSac, totalPrice, jurosSac, jurosPrice,
                DiferencaTotalPago: totalPrice - totalSac,
                DiferencaJuros: jurosPrice - jurosSac,
                sac[0].Valor, price[0].Valor, sac[^1].Valor, price[^1].Valor,
                MesCruzamento: MesCruzamento(sac, price),
                SistemaMenorCustoTotal: Menor(totalSac, totalPrice),
                SistemaMenorParcelaInicial: Menor(sac[0].Valor, price[0].Valor));
        }

        /// <summary>Primeiro mês em que a parcela do SAC fica menor que a do Price; null se isso nunca acontece.</summary>
        private static int? MesCruzamento(IReadOnlyList<Parcela> sac, IReadOnlyList<Parcela> price)
        {
            for (int i = 0; i < Math.Min(sac.Count, price.Count); i++)
            {
                if (sac[i].Valor < price[i].Valor)
                    return sac[i].Numero;
            }
            return null;
        }

        private static string Menor(decimal sac, decimal price) =>
            sac < price ? Sac : price < sac ? Price : Empate;
    }
}
