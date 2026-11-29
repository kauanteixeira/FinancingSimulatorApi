using System.ComponentModel.DataAnnotations;
using SimuladorFinanciamentoApi.Configuration;

namespace SimuladorFinanciamentoApi.DTOs.Requests
{
    /// <summary>Dados comuns de qualquer simulação de financiamento (sem o sistema de amortização).</summary>
    public class FinanciamentoRequestDto
    {
        [Required(ErrorMessage = "O valor do imóvel é obrigatório.")]
        [Range(typeof(decimal), LimitesSimulacao.ValorImovelMinimo, LimitesSimulacao.ValorImovelMaximo,
            ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "O valor do imóvel deve estar entre R$ 1 e R$ 100.000.000.")]
        public decimal ValorImovel { get; set; }

        [Required(ErrorMessage = "O valor de entrada é obrigatório.")]
        [Range(typeof(decimal), LimitesSimulacao.ValorEntradaMinimo, LimitesSimulacao.ValorImovelMaximo,
            ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "O valor de entrada deve estar entre R$ 0 e R$ 100.000.000.")]
        public decimal ValorEntrada { get; set; }

        /// <summary>Percentual ao mês (1 = 1% a.m.).</summary>
        [Required(ErrorMessage = "A taxa de juros é obrigatória.")]
        [Range(typeof(decimal), LimitesSimulacao.TaxaJurosMinima, LimitesSimulacao.TaxaJurosMaxima,
            ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "A taxa de juros deve estar entre 0,01% e 15% ao mês.")]
        public decimal TaxaJuros { get; set; }

        [Required(ErrorMessage = "O prazo do financiamento é obrigatório.")]
        [Range(LimitesSimulacao.PrazoMinimoMeses, LimitesSimulacao.PrazoMaximoMeses, ErrorMessage = "O prazo do financiamento deve estar entre 1 e 420 meses.")]
        public int PrazoFinanciamento { get; set; }

        /// <summary>Custos adicionais opcionais. Sem este objeto, a resposta não traz custos e o comportamento é o de antes.</summary>
        public CustosAdicionaisRequestDto? Custos { get; set; }
    }
}
