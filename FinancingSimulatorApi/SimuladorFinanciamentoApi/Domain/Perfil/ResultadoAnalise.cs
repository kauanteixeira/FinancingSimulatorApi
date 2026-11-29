namespace SimuladorFinanciamentoApi.Domain.Perfil
{
    /// <summary>Nota de um componente do score. Pontos vão de 0 até o peso.</summary>
    public sealed record ComponenteScore(string Chave, string Nome, decimal Peso, decimal Pontos, string Descricao);

    public sealed record Recomendacao(
        string Sistema,
        string Justificativa,
        decimal PrimeiraParcelaSac,
        decimal PrimeiraParcelaPrice,
        decimal TotalJurosSac,
        decimal TotalJurosPrice,
        bool CabeSac,
        bool CabePrice);

    /// <summary>Caminhos para o financiamento caber, calculados para o Price (menor parcela inicial).</summary>
    public sealed record PlanoAjuste(
        string SistemaReferencia,
        decimal EntradaAdicionalNecessaria,
        int? PrazoQueCabeMeses,
        decimal ValorMaximoImovelMesmaEntrada,
        bool ReservaCobreEntradaAdicional,
        string Resumo);

    public sealed record AnalisePerfil(
        decimal RendaBrutaTotal,
        decimal RendaLiquidaTotal,
        decimal RendaLivre,
        decimal LimiteBanco,
        decimal LimiteSaudavel,
        decimal ParcelaMaximaRecomendada,
        int Score,
        string Semaforo,
        IReadOnlyList<ComponenteScore> Componentes,
        IReadOnlyList<string> PontosFortes,
        IReadOnlyList<string> PontosAtencao,
        string Aviso,
        Recomendacao? Recomendacao,
        PlanoAjuste? PlanoAjuste);

    public static class Semaforos
    {
        public const string Verde = "verde";
        public const string Amarelo = "amarelo";
        public const string Vermelho = "vermelho";
    }
}
