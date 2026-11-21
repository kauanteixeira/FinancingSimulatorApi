namespace SimuladorFinanciamentoApi.Domain
{
    public enum TipoFinanciamento
    {
        Sac,
        Price
    }

    public static class TipoFinanciamentoExtensions
    {
        /// <summary>Aceita "SAC" e "PRICE" sem diferenciar maiúsculas e minúsculas (rejeita números).</summary>
        public static bool TryParse(string? texto, out TipoFinanciamento tipo)
        {
            var normalizado = texto?.Trim();
            foreach (var valor in Enum.GetValues<TipoFinanciamento>())
            {
                if (string.Equals(valor.ToString(), normalizado, StringComparison.OrdinalIgnoreCase))
                {
                    tipo = valor;
                    return true;
                }
            }

            tipo = default;
            return false;
        }

        /// <summary>Forma persistida e exibida na API: "SAC" ou "PRICE".</summary>
        public static string ParaTexto(this TipoFinanciamento tipo) => tipo.ToString().ToUpperInvariant();
    }
}
