using System.ComponentModel.DataAnnotations;

namespace SimuladorFinanciamentoApi.DTOs.Requests
{
    public class CompararSalvasRequestDto
    {
        /// <summary>Ids de 2 ou 3 simulações salvas do próprio usuário, sem repetição.</summary>
        [Required(ErrorMessage = "Informe os ids das simulações que serão comparadas.")]
        public List<int>? Ids { get; set; }
    }
}
