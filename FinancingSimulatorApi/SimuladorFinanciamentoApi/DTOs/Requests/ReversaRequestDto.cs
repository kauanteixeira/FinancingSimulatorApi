using System.ComponentModel.DataAnnotations;
using SimuladorFinanciamentoApi.Configuration;

namespace SimuladorFinanciamentoApi.DTOs.Requests
{
    /// <summary>"Quanto posso comprar?" a partir da parcela que o usuário aguenta.</summary>
    public class ReversaRequestDto
    {
        /// <summary>Maior valor de parcela (primeira parcela, no SAC) que o usuário aguenta pagar.</summary>
        [Required(ErrorMessage = "A parcela máxima é obrigatória.")]
        [Range(typeof(decimal), LimitesSimulacao.ParcelaMaximaMinima, LimitesSimulacao.ParcelaMaximaMaxima,
            ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "A parcela máxima deve estar entre R$ 0,01 e R$ 10.000.000.")]
        public decimal? ParcelaMaxima { get; set; }

        /// <summary>Percentual ao mês (1 = 1% a.m.).</summary>
        [Required(ErrorMessage = "A taxa de juros é obrigatória.")]
        [Range(typeof(decimal), LimitesSimulacao.TaxaJurosMinima, LimitesSimulacao.TaxaJurosMaxima,
            ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "A taxa de juros deve estar entre 0,01% e 15% ao mês.")]
        public decimal? TaxaJuros { get; set; }

        [Required(ErrorMessage = "O prazo é obrigatório.")]
        [Range(LimitesSimulacao.PrazoMinimoMeses, LimitesSimulacao.PrazoMaximoMeses, ErrorMessage = "O prazo deve estar entre 1 e 420 meses.")]
        public int? PrazoMeses { get; set; }

        /// <summary>Entrada disponível (opcional, padrão 0).</summary>
        [Range(typeof(decimal), LimitesSimulacao.ValorEntradaMinimo, LimitesSimulacao.ValorImovelMaximo,
            ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "O valor de entrada deve estar entre R$ 0 e R$ 100.000.000.")]
        public decimal ValorEntrada { get; set; }
    }
}
