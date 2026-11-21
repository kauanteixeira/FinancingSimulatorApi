namespace SimuladorFinanciamentoApi.DTOs.Responses
{
    public class ResultadoReversaDto
    {
        /// <summary>Maior valor que pode ser financiado sem a primeira parcela passar da parcela máxima.</summary>
        public decimal ValorFinanciavel { get; set; }

        /// <summary>Valor financiável mais a entrada, limitado ao teto de R$ 100.000.000.</summary>
        public decimal ImovelMaximo { get; set; }

        /// <summary>Primeira parcela do cronograma recalculado para esse financiamento (nunca maior que a parcela máxima).</summary>
        public decimal PrimeiraParcela { get; set; }

        public decimal TotalJuros { get; set; }
        public bool LimitadoAoTeto { get; set; }
    }

    public class ReversaResponseDto
    {
        public ResultadoReversaDto Sac { get; set; } = null!;
        public ResultadoReversaDto Price { get; set; } = null!;
    }
}
