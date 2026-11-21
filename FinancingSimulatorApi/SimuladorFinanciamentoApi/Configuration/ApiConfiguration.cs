using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Configuration
{
    public static class ApiConfiguration
    {
        /// <summary>Troca o ProblemDetails padrão de validação (400) pelo envelope { success, message, data }.</summary>
        public static IServiceCollection AddRespostaDeValidacaoPadrao(this IServiceCollection services)
        {
            services.Configure<ApiBehaviorOptions>(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var mensagens = context.ModelState
                        .Where(e => e.Value?.Errors.Count > 0)
                        .SelectMany(e => e.Value!.Errors.Select(erro => MensagemLegivel(e.Key, erro)))
                        .Distinct();

                    var mensagem = string.Join(" ", mensagens);
                    return new BadRequestObjectResult(ApiResponseDto<object>.Fail(
                        string.IsNullOrWhiteSpace(mensagem) ? "Requisição inválida." : mensagem));
                };
            });
            return services;
        }

        // Erros de JSON malformado ou de tipo errado chegam em inglês e com detalhes técnicos (caminho, linha, byte).
        // As mensagens da aplicação são todas em português, então o que vier do framework vira texto genérico.
        private static string MensagemLegivel(string campo, ModelError erro)
        {
            var doFramework = erro.Exception != null
                || string.IsNullOrWhiteSpace(erro.ErrorMessage)
                || erro.ErrorMessage.Contains("LineNumber")
                || erro.ErrorMessage.StartsWith("The ")
                || erro.ErrorMessage.StartsWith("A non-empty");

            if (!doFramework)
                return erro.ErrorMessage;

            var nome = campo.TrimStart('$', '.');
            return string.IsNullOrEmpty(nome) ? "Corpo da requisição inválido." : $"O campo '{nome}' é inválido.";
        }
    }
}
