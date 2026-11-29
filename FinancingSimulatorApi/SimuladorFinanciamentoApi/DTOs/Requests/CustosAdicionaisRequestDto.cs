using System.ComponentModel.DataAnnotations;
using SimuladorFinanciamentoApi.Configuration;

namespace SimuladorFinanciamentoApi.DTOs.Requests
{
    /// <summary>
    /// Custos adicionais opcionais (parcela real e CET). Regra: campo informado vale; campo ausente usa o padrão de
    /// referência didática se <see cref="UsarReferenciaDidatica"/> for true, senão zero.
    /// </summary>
    public class CustosAdicionaisRequestDto
    {
        public bool UsarReferenciaDidatica { get; set; }

        /// <summary>Seguro MIP, % ao mês sobre o saldo de abertura.</summary>
        [Range(typeof(decimal), "0", LimitesSimulacao.PercentualMensalCustoMaximo, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "O percentual mensal do seguro MIP deve estar entre 0 e 5.")]
        public decimal? MipPercentualMensal { get; set; }

        /// <summary>Seguro DFI, % ao mês sobre o valor do imóvel.</summary>
        [Range(typeof(decimal), "0", LimitesSimulacao.PercentualMensalCustoMaximo, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "O percentual mensal do seguro DFI deve estar entre 0 e 5.")]
        public decimal? DfiPercentualMensal { get; set; }

        [Range(typeof(decimal), "0", LimitesSimulacao.TaxaAdministracaoMaxima, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "A taxa de administração mensal deve estar entre R$ 0 e R$ 10.000.")]
        public decimal? TaxaAdministracaoMensal { get; set; }

        [Range(typeof(decimal), "0", LimitesSimulacao.PercentualInicialMaximo, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "O percentual de ITBI deve estar entre 0 e 10.")]
        public decimal? ItbiPercentual { get; set; }

        [Range(typeof(decimal), "0", LimitesSimulacao.PercentualInicialMaximo, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "O percentual de escritura e registro deve estar entre 0 e 10.")]
        public decimal? RegistroPercentual { get; set; }

        [Range(typeof(decimal), "0", LimitesSimulacao.AvaliacaoMaxima, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "A taxa de avaliação deve estar entre R$ 0 e R$ 100.000.")]
        public decimal? Avaliacao { get; set; }
    }
}
