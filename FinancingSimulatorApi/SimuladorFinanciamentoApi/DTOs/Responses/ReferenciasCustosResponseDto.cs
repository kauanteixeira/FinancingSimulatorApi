namespace SimuladorFinanciamentoApi.DTOs.Responses
{
    public class ReferenciasCustosResponseDto
    {
        public decimal MipPercentualMensal { get; set; }
        public decimal DfiPercentualMensal { get; set; }
        public decimal TaxaAdministracaoMensal { get; set; }
        public decimal ItbiPercentual { get; set; }
        public decimal RegistroPercentual { get; set; }
        public decimal Avaliacao { get; set; }

        /// <summary>"referência didática, confirme com seu banco". O front deve exibir junto aos valores.</summary>
        public string Rotulo { get; set; } = string.Empty;
    }
}
