using System.ComponentModel.DataAnnotations;
using SimuladorFinanciamentoApi.Configuration;

namespace SimuladorFinanciamentoApi.DTOs.Requests
{
    public class AporteRequestDto
    {
        /// <summary>"Mensal" (mesmo valor todo mês a partir de mesInicial) ou "Unica" (um aporte no mês mesInicial).</summary>
        [Required(ErrorMessage = "O tipo do aporte é obrigatório (Mensal ou Unica).")]
        public string Tipo { get; set; } = string.Empty;

        [Required(ErrorMessage = "O valor do aporte é obrigatório.")]
        [Range(typeof(decimal), "0.01", LimitesSimulacao.ValorImovelMaximo, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "O valor do aporte deve estar entre R$ 0,01 e R$ 100.000.000.")]
        public decimal? Valor { get; set; }

        /// <summary>Mês do aporte (Unica) ou mês em que os aportes mensais começam. Entre 1 e o prazo.</summary>
        [Required(ErrorMessage = "O mês inicial do aporte é obrigatório.")]
        [Range(LimitesSimulacao.PrazoMinimoMeses, LimitesSimulacao.PrazoMaximoMeses, ErrorMessage = "O mês do aporte deve estar entre 1 e 420.")]
        public int? MesInicial { get; set; }

        /// <summary>"ReduzirPrazo" ou "ReduzirParcela".</summary>
        [Required(ErrorMessage = "O efeito do aporte é obrigatório (ReduzirPrazo ou ReduzirParcela).")]
        public string Efeito { get; set; } = string.Empty;
    }

    /// <summary>Simulação (com sistema) mais o aporte. O objeto custos, herdado, não se aplica a esta rota e é ignorado.</summary>
    public class AmortizacaoExtraRequestDto : SimulacaoRequestDto
    {
        [Required(ErrorMessage = "Informe os dados do aporte (amortizacaoExtra).")]
        public AporteRequestDto? AmortizacaoExtra { get; set; }
    }
}
