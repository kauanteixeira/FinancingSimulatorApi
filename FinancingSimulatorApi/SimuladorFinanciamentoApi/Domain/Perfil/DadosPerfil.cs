namespace SimuladorFinanciamentoApi.Domain.Perfil
{
    /// <summary>Financiamento que o usuário quer avaliar (opcional). Taxa em percentual ao mês.</summary>
    public sealed record ObjetivoFinanciamento(decimal ValorImovel, decimal ValorEntrada, decimal TaxaJuros, int PrazoMeses);

    public sealed record DadosPerfil(
        decimal RendaBruta,
        decimal RendaLiquida,
        decimal DespesasFixas,
        decimal ParcelasDividas,
        int TempoServicoMeses,
        int TempoRegistroMeses,
        decimal RendaAdicional,
        decimal ReservaFinanceira,
        ObjetivoFinanciamento? Objetivo);
}
