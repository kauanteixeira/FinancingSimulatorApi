namespace SimuladorFinanciamentoApi.Configuration
{
    /// <summary>Configuração do JWT, validada na inicialização (falha rápido se estiver errada).</summary>
    public sealed class JwtOptions
    {
        public const int TamanhoMinimoChaveBytes = 32;
        public const int DuracaoTokenHoras = 2;
        public static readonly TimeSpan ToleranciaDeRelogio = TimeSpan.FromSeconds(30);

        public required string Key { get; init; }
        public required string Issuer { get; init; }
        public required string Audience { get; init; }

        public static JwtOptions Carregar(IConfiguration configuration)
        {
            var key = configuration["Jwt:Key"];
            var issuer = configuration["Jwt:Issuer"];
            var audience = configuration["Jwt:Audience"];

            if (string.IsNullOrWhiteSpace(key) || System.Text.Encoding.UTF8.GetByteCount(key) < TamanhoMinimoChaveBytes)
                throw new InvalidOperationException(
                    $"Jwt:Key ausente ou curta demais (mínimo {TamanhoMinimoChaveBytes} bytes). Configure via User Secrets ou variável de ambiente Jwt__Key.");
            if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
                throw new InvalidOperationException("Jwt:Issuer e Jwt:Audience são obrigatórios.");

            return new JwtOptions { Key = key, Issuer = issuer, Audience = audience };
        }
    }
}
