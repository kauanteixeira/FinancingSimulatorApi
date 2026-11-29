namespace SimuladorFinanciamentoApi.Configuration
{
    /// <summary>Faixas aceitas na simulação. Constantes de texto porque atributos de validação exigem constantes.</summary>
    public static class LimitesSimulacao
    {
        public const string ValorImovelMinimo = "1";
        public const string ValorImovelMaximo = "100000000";
        public const string ValorEntradaMinimo = "0";
        public const string ParcelaMaximaMinima = "0.01";
        public const string ParcelaMaximaMaxima = "10000000";
        public const string TaxaJurosMinima = "0.01";
        public const string TaxaJurosMaxima = "15";
        public const string PercentualMensalCustoMaximo = "5";   // MIP e DFI, em % ao mês
        public const string TaxaAdministracaoMaxima = "10000";   // R$ por mês
        public const string PercentualInicialMaximo = "10";      // ITBI e registro, em % do imóvel
        public const string AvaliacaoMaxima = "100000";          // R$
        public const int PrazoMinimoMeses = 1;
        public const int PrazoMaximoMeses = 420;
    }
}
