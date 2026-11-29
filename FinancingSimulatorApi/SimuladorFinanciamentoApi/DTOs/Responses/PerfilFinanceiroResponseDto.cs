namespace SimuladorFinanciamentoApi.DTOs.Responses
{
    public class ObjetivoFinanciamentoResponseDto
    {
        public decimal ValorImovel { get; set; }
        public decimal ValorEntrada { get; set; }
        public decimal TaxaJuros { get; set; }
        public int PrazoMeses { get; set; }
    }

    /// <summary>Perfil salvo do próprio usuário.</summary>
    public class PerfilFinanceiroResponseDto
    {
        public decimal RendaBruta { get; set; }
        public decimal RendaLiquida { get; set; }
        public decimal RendaAdicional { get; set; }
        public decimal DespesasFixas { get; set; }
        public decimal ParcelasDividas { get; set; }
        public int TempoServicoMeses { get; set; }
        public int TempoRegistroMeses { get; set; }
        public decimal ReservaFinanceira { get; set; }
        public ObjetivoFinanciamentoResponseDto? Objetivo { get; set; }
        public DateTime DataAtualizacao { get; set; }
    }
}
