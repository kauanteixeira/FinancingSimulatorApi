namespace SimuladorFinanciamentoApi.Domain.Custos
{
    /// <summary>
    /// Custos efetivos de uma simulação, já resolvidos (informados ou referência didática). É o que se guarda em
    /// ParametrosJson, para o detalhe reproduzir o resultado mesmo que os padrões mudem depois.
    /// Percentuais em "por cento" (0,03 = 0,03%).
    /// </summary>
    public sealed record CustosAdicionais(
        decimal MipPercentualMensal,
        decimal DfiPercentualMensal,
        decimal TaxaAdministracaoMensal,
        decimal ItbiPercentual,
        decimal RegistroPercentual,
        decimal Avaliacao,
        bool ReferenciaDidatica);

    /// <summary>Padrões de referência didática (seção "ReferenciasDidaticas" do appsettings). Não vêm de nenhum banco real.</summary>
    public sealed class ReferenciasDidaticas
    {
        public const string Rotulo = "referência didática, confirme com seu banco";

        public decimal MipPercentualMensal { get; set; } = 0.03m;
        public decimal DfiPercentualMensal { get; set; } = 0.012m;
        public decimal TaxaAdministracaoMensal { get; set; } = 25m;
        public decimal ItbiPercentual { get; set; } = 2m;
        public decimal RegistroPercentual { get; set; } = 1.5m;
        public decimal Avaliacao { get; set; } = 3500m;

        public void Validar()
        {
            if (new[] { MipPercentualMensal, DfiPercentualMensal, TaxaAdministracaoMensal, ItbiPercentual, RegistroPercentual, Avaliacao }.Any(v => v < 0))
                throw new InvalidOperationException("ReferenciasDidaticas: nenhum valor pode ser negativo.");
        }
    }

    public sealed record ResultadoCustos(
        decimal TotalSeguroMip,
        decimal TotalSeguroDfi,
        decimal TotalTaxaAdministracao,
        decimal TotalPagoFinanciamento,
        decimal Itbi,
        decimal RegistroEscritura,
        decimal Avaliacao,
        decimal CustosIniciais,
        decimal CustoTotalOperacao,
        decimal EntradaRealNecessaria,
        decimal? CetMensal,
        decimal? CetAnual,
        bool ReferenciaDidatica,
        CustosAdicionais ParametrosUsados);
}
