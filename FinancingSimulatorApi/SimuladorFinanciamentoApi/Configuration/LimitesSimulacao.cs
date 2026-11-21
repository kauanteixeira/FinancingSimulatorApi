namespace SimuladorFinanciamentoApi.Configuration
{
    /// <summary>Faixas aceitas na simulação. Constantes de texto porque atributos de validação exigem constantes.</summary>
    public static class LimitesSimulacao
    {
        public const string ValorImovelMinimo = "1";
        public const string ValorImovelMaximo = "100000000";
        public const string ValorEntradaMinimo = "0";
        public const string TaxaJurosMinima = "0.01";
        public const string TaxaJurosMaxima = "15";
        public const int PrazoMinimoMeses = 1;
        public const int PrazoMaximoMeses = 420;
    }
}
