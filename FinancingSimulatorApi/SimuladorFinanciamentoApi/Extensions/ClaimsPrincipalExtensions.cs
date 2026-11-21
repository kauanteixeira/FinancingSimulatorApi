using System.Security.Claims;

namespace SimuladorFinanciamentoApi.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>Lê o Id do usuário do claim NameIdentifier do token, sem lançar exceção.</summary>
        public static bool TryObterUsuarioId(this ClaimsPrincipal user, out int usuarioId)
        {
            return int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId);
        }
    }
}
