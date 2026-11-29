using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Middleware
{
    /// <summary>
    /// 403 (autenticado, mas sem o perfil exigido) sai no envelope com message.
    /// O 401 do JWT (token ausente, inválido ou expirado) continua padrão e SEM corpo: o frontend depende disso
    /// para limpar o token e redirecionar para /login.
    /// </summary>
    public class RespostaDeAutorizacaoHandler : IAuthorizationMiddlewareResultHandler
    {
        private readonly AuthorizationMiddlewareResultHandler _padrao = new();

        public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
        {
            if (authorizeResult.Forbidden)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(ApiResponseDto<object>.Fail("Você não tem permissão para acessar este recurso."));
                return;
            }

            await _padrao.HandleAsync(next, context, policy, authorizeResult);
        }
    }
}
