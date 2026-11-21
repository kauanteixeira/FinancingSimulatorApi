using System.ComponentModel.DataAnnotations;
using System.Text;

namespace SimuladorFinanciamentoApi.Validators
{
    /// <summary>
    /// Política de senha: 8 ou mais caracteres, maiúscula, minúscula, número e caractere especial,
    /// no máximo 72 bytes (limite do BCrypt; acima disso o hash ignoraria o restante da senha).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
    public sealed class SenhaForteAttribute : ValidationAttribute
    {
        public const int MinimoCaracteres = 8;
        public const int MaximoBytes = 72;
        public const string Mensagem =
            "A senha deve ter de 8 a 72 caracteres, com letra maiúscula, letra minúscula, número e caractere especial.";

        public SenhaForteAttribute() : base(Mensagem) { }

        public static bool EhValida(string? senha) =>
            senha != null
            && senha.Length >= MinimoCaracteres
            && Encoding.UTF8.GetByteCount(senha) <= MaximoBytes
            && senha.Any(char.IsUpper)
            && senha.Any(char.IsLower)
            && senha.Any(char.IsDigit)
            && senha.Any(c => !char.IsLetterOrDigit(c));

        // Nulo fica por conta do [Required] (mensagem própria).
        public override bool IsValid(object? value) => value is not string senha || EhValida(senha);
    }
}
