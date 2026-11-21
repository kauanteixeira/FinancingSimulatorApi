using Microsoft.AspNetCore.Mvc;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Extensions;

namespace SimuladorFinanciamentoApi.Controllers
{
    public abstract class ApiControllerBase : ControllerBase
    {
        /// <summary>
        /// Id e perfil de quem fez a requisição, lidos do token. Só é chamado em ações com [Authorize];
        /// se o token não trouxer um Id válido, o middleware de exceções responde 401.
        /// </summary>
        protected UsuarioAutenticado Solicitante() =>
            User.TryObterUsuarioAutenticado(out var usuario) ? usuario : throw new UnauthorizedAccessException();
    }
}
