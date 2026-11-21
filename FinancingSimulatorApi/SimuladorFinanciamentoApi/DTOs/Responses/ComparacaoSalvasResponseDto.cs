namespace SimuladorFinanciamentoApi.DTOs.Responses
{
    public class ItemComparacaoSalvaDto
    {
        public int Id { get; set; }
        public DateTime DataCriacao { get; set; }
        public string Sistema { get; set; } = string.Empty;

        // Parâmetros da simulação
        public decimal ValorImovel { get; set; }
        public decimal ValorEntrada { get; set; }
        public decimal TaxaJuros { get; set; }
        public int PrazoMeses { get; set; }

        // Resultado
        public decimal PrimeiraParcela { get; set; }
        public decimal TotalPago { get; set; }
        public decimal TotalJuros { get; set; }

        /// <summary>Só existe quando a simulação foi salva com custos adicionais.</summary>
        public decimal? CetAnual { get; set; }

        /// <summary>Verdadeiro para quem tem o menor total pago (em empate, para todos os empatados).</summary>
        public bool MenorTotalPago { get; set; }
        public bool MenorPrimeiraParcela { get; set; }
    }

    public class ComparacaoSalvasResponseDto
    {
        public List<ItemComparacaoSalvaDto> Simulacoes { get; set; } = new();
    }
}
