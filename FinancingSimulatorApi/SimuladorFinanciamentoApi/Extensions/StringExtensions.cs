namespace SimuladorFinanciamentoApi.Extensions
{
    public static class StringExtensions
    {
        /// <summary>E-mail sem espaços nas pontas e em minúsculas (comparação e unicidade).</summary>
        public static string NormalizarEmail(this string email) => email.Trim().ToLowerInvariant();
    }
}
