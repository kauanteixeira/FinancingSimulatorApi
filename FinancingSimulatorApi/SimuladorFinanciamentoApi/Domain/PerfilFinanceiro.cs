namespace SimuladorFinanciamentoApi.Domain
{
    /// <summary>Perfil financeiro salvo (um por usuário). Dado pessoal sensível: nunca vai para log.</summary>
    public class PerfilFinanceiro
    {
        public int Id { get; set; }

        public int UsuarioId { get; set; }
        public Usuario Usuario { get; set; } = null!;

        public decimal RendaBruta { get; set; }
        public decimal RendaLiquida { get; set; }
        public decimal RendaAdicional { get; set; }
        public decimal DespesasFixas { get; set; }
        public decimal ParcelasDividas { get; set; }
        public int TempoServicoMeses { get; set; }
        public int TempoRegistroMeses { get; set; }
        public decimal ReservaFinanceira { get; set; }

        // Objetivo opcional (financiamento que o usuário quer avaliar).
        public decimal? ObjetivoValorImovel { get; set; }
        public decimal? ObjetivoValorEntrada { get; set; }
        public decimal? ObjetivoTaxaJuros { get; set; }
        public int? ObjetivoPrazoMeses { get; set; }

        public DateTime DataAtualizacao { get; set; } = DateTime.UtcNow;
    }
}
