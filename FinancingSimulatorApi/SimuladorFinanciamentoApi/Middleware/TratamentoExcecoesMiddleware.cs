using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Exceptions;

namespace SimuladorFinanciamentoApi.Middleware
{
    /// <summary>
    /// Converte exceções em respostas no envelope { success, message, data }.
    /// Exceções inesperadas viram 500 genérico: a mensagem real e o stack trace só vão para o log (com o traceId).
    /// </summary>
    public class TratamentoExcecoesMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<TratamentoExcecoesMiddleware> _logger;

        public TratamentoExcecoesMiddleware(RequestDelegate next, ILogger<TratamentoExcecoesMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // Cliente desistiu da requisição; nada a responder.
            }
            catch (Exception ex) when (!context.Response.HasStarted)
            {
                var (status, mensagem) = ex switch
                {
                    RegraDeNegocioException => (StatusCodes.Status400BadRequest, ex.Message),
                    RecursoNaoEncontradoException => (StatusCodes.Status404NotFound, ex.Message),
                    UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Usuário não autenticado."),
                    AcessoNegadoException => (StatusCodes.Status403Forbidden, ex.Message),
                    ConflitoException => (StatusCodes.Status409Conflict, ex.Message),
                    BadHttpRequestException bad when bad.StatusCode == StatusCodes.Status413PayloadTooLarge
                        => (StatusCodes.Status413PayloadTooLarge, "O corpo da requisição excede o tamanho máximo permitido."),
                    BadHttpRequestException => (StatusCodes.Status400BadRequest, "Requisição inválida."),
                    _ => (StatusCodes.Status500InternalServerError, "Ocorreu um erro interno. Tente novamente mais tarde.")
                };

                if (status >= 500)
                    _logger.LogError(ex, "Erro não tratado. TraceId {TraceId}", context.TraceIdentifier);
                else
                    _logger.LogInformation("Requisição rejeitada com {Status}: {Tipo}. TraceId {TraceId}", status, ex.GetType().Name, context.TraceIdentifier);

                context.Response.Clear();
                context.Response.StatusCode = status;
                await context.Response.WriteAsJsonAsync(ApiResponseDto<object>.Fail(mensagem));
            }
        }
    }
}
