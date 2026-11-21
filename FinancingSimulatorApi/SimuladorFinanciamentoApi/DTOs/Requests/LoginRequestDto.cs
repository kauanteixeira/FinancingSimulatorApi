using System.ComponentModel.DataAnnotations;
using SimuladorFinanciamentoApi.Extensions;

namespace SimuladorFinanciamentoApi.DTOs.Requests
{
    public class LoginRequestDto
    {
        private string _email = null!;

        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
        [StringLength(254, ErrorMessage = "O e-mail deve ter no máximo 254 caracteres.")]
        public string Email
        {
            get => _email;
            set => _email = value?.NormalizarEmail()!;
        }

        // Sem tamanho mínimo: contas antigas (mínimo 6) precisam continuar entrando.
        [Required(ErrorMessage = "A senha é obrigatória.")]
        [StringLength(100, ErrorMessage = "A senha deve ter no máximo 100 caracteres.")]
        public string Senha { get; set; } = null!;
    }
}
