using System.ComponentModel.DataAnnotations;
using SimuladorFinanciamentoApi.Configuration;

namespace SimuladorFinanciamentoApi.DTOs.Requests
{
    public class SimulacaoRequestDto
    {
        [Required(ErrorMessage = "O valor do imóvel é obrigatório.")]
        [Range(typeof(decimal), "1", "79228162514264337593543950335", ErrorMessage = "O valor do imóvel deve ser maior que zero.")]
        public decimal ValorImovel { get; set; }

        [Required(ErrorMessage = "O valor de entrada é obrigatório.")]
        [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "O valor de entrada deve ser um número positivo.")]
        public decimal ValorEntrada { get; set; }

        /// <summary>Percentual ao mês (1 = 1% a.m.).</summary>
        [Required(ErrorMessage = "A taxa de juros é obrigatória.")]
        [Range(typeof(decimal), LimitesSimulacao.TaxaJurosMinima, LimitesSimulacao.TaxaJurosMaxima,
            ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "A taxa de juros deve ser um número positivo.")]
        public decimal TaxaJuros { get; set; }

        [Required(ErrorMessage = "O prazo do financiamento é obrigatório.")]
        [Range(LimitesSimulacao.PrazoMinimoMeses, LimitesSimulacao.PrazoMaximoMeses, ErrorMessage = "O prazo do financiamento deve ser um número positivo.")]
        public int PrazoFinanciamento { get; set; }

        [Required(ErrorMessage = "O tipo de financiamento é obrigatório.")]
        public string TipoFinanciamento { get; set; } = string.Empty;
    }
}
