using System.Text.Json;
using SimuladorFinanciamentoApi.Domain.Custos;

namespace SimuladorFinanciamentoApi.Domain
{
    /// <summary>
    /// Parâmetros efetivos de uma simulação salva, guardados em Simulacao.ParametrosJson (jsonb).
    /// Servem para o detalhe reproduzir o resultado original sem depender de padrões que podem mudar depois.
    /// </summary>
    public sealed record ParametrosSimulacao(
        decimal ValorImovel,
        decimal ValorEntrada,
        decimal TaxaJuros,
        int PrazoMeses,
        string Sistema,
        CustosAdicionais? Custos = null)
    {
        private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web);

        public string Serializar() => JsonSerializer.Serialize(this, Opcoes);

        public static ParametrosSimulacao? Desserializar(string? json) =>
            string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<ParametrosSimulacao>(json, Opcoes);
    }

    public static class VersoesCalculo
    {
        /// <summary>Simulações anteriores à etapa 2 (sem ParametrosJson): recalculadas com as regras atuais.</summary>
        public const int Legado = 1;

        /// <summary>Simulações salvas com ParametrosJson. Mudanças futuras nas fórmulas devem incrementar este número.</summary>
        public const int Atual = 2;
    }
}
