using System.Security.Claims;
using SimuladorFinanciamentoApi.Domain;

namespace SimuladorFinanciamentoApi.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>
        /// Lê Id e perfil do token, sem lançar exceção. Token sem claim de role (emitido antes dos perfis existirem)
        /// é tratado como Usuario, nunca como Admin.
        /// </summary>
        public static bool TryObterUsuarioAutenticado(this ClaimsPrincipal user, out UsuarioAutenticado usuario)
        {
            usuario = null!;
            if (!int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
                return false;

            var role = user.IsInRole(Perfis.Admin) ? Perfis.Admin : Perfis.Usuario;
            usuario = new UsuarioAutenticado(id, role);
            return true;
        }
    }
}
