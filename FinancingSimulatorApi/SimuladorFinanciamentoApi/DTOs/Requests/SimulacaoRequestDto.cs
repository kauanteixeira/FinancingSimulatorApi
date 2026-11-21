using System.ComponentModel.DataAnnotations;

namespace SimuladorFinanciamentoApi.DTOs.Requests
{
    public class SimulacaoRequestDto : FinanciamentoRequestDto
    {
        [Required(ErrorMessage = "O tipo de financiamento é obrigatório.")]
        public string TipoFinanciamento { get; set; } = string.Empty;
    }
}
