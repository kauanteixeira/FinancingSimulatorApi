using System.ComponentModel.DataAnnotations;
using SimuladorFinanciamentoApi.Extensions;

namespace SimuladorFinanciamentoApi.DTOs.Requests
{
    public class AtualizarUsuarioRequestDto
    {
        private string _email = null!;

        [Required(ErrorMessage = "O nome é obrigatório.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 100 caracteres.")]
        public string Nome { get; set; } = null!;

        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
        [StringLength(254, ErrorMessage = "O e-mail deve ter no máximo 254 caracteres.")]
        public string Email
        {
            get => _email;
            set => _email = value?.NormalizarEmail()!;
        }
    }
}
