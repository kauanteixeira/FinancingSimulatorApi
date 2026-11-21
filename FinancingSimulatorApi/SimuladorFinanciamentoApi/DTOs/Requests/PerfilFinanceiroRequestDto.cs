using System.ComponentModel.DataAnnotations;

namespace SimuladorFinanciamentoApi.DTOs.Requests
{
    /// <summary>Financiamento que o usuário quer avaliar contra o perfil. Mesmos limites das simulações.</summary>
    public class ObjetivoFinanciamentoRequestDto
    {
        [Required(ErrorMessage = "O valor do imóvel do objetivo é obrigatório.")]
        [Range(typeof(decimal), Configuration.LimitesSimulacao.ValorImovelMinimo, Configuration.LimitesSimulacao.ValorImovelMaximo,
            ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "O valor do imóvel do objetivo deve estar entre R$ 1 e R$ 100.000.000.")]
        public decimal? ValorImovel { get; set; }

        [Required(ErrorMessage = "O valor de entrada do objetivo é obrigatório.")]
        [Range(typeof(decimal), Configuration.LimitesSimulacao.ValorEntradaMinimo, Configuration.LimitesSimulacao.ValorImovelMaximo,
            ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "O valor de entrada do objetivo deve estar entre R$ 0 e R$ 100.000.000.")]
        public decimal? ValorEntrada { get; set; }

        /// <summary>Percentual ao mês.</summary>
        [Required(ErrorMessage = "A taxa de juros do objetivo é obrigatória.")]
        [Range(typeof(decimal), Configuration.LimitesSimulacao.TaxaJurosMinima, Configuration.LimitesSimulacao.TaxaJurosMaxima,
            ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "A taxa de juros do objetivo deve estar entre 0,01% e 15% ao mês.")]
        public decimal? TaxaJuros { get; set; }

        [Required(ErrorMessage = "O prazo do objetivo é obrigatório.")]
        [Range(Configuration.LimitesSimulacao.PrazoMinimoMeses, Configuration.LimitesSimulacao.PrazoMaximoMeses,
            ErrorMessage = "O prazo do objetivo deve estar entre 1 e 420 meses.")]
        public int? PrazoMeses { get; set; }
    }

    /// <summary>
    /// Dados do perfil financeiro. Não pede idade, tipo de vínculo, cota nem outros dados além destes.
    /// Obrigatórios ficam como nulos aceitos + [Required] para que campo ausente gere 400 em vez de virar zero.
    /// </summary>
    public class PerfilFinanceiroRequestDto
    {
        private const string Min = "0";
        private const string Max = "10000000";

        [Required(ErrorMessage = "A renda bruta é obrigatória.")]
        [Range(typeof(decimal), Min, Max, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "A renda bruta deve estar entre R$ 0 e R$ 10.000.000.")]
        public decimal? RendaBruta { get; set; }

        [Required(ErrorMessage = "A renda líquida é obrigatória.")]
        [Range(typeof(decimal), Min, Max, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "A renda líquida deve estar entre R$ 0 e R$ 10.000.000.")]
        public decimal? RendaLiquida { get; set; }

        /// <summary>Renda de cônjuge ou familiar (opcional, padrão 0).</summary>
        [Range(typeof(decimal), Min, Max, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "A renda adicional deve estar entre R$ 0 e R$ 10.000.000.")]
        public decimal RendaAdicional { get; set; }

        [Required(ErrorMessage = "As despesas fixas são obrigatórias.")]
        [Range(typeof(decimal), Min, Max, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "As despesas fixas devem estar entre R$ 0 e R$ 10.000.000.")]
        public decimal? DespesasFixas { get; set; }

        [Required(ErrorMessage = "As parcelas de dívidas são obrigatórias (informe 0 se não houver).")]
        [Range(typeof(decimal), Min, Max, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "As parcelas de dívidas devem estar entre R$ 0 e R$ 10.000.000.")]
        public decimal? ParcelasDividas { get; set; }

        /// <summary>Tempo no emprego atual, em meses.</summary>
        [Required(ErrorMessage = "O tempo de serviço é obrigatório.")]
        [Range(0, 600, ErrorMessage = "O tempo de serviço deve estar entre 0 e 600 meses.")]
        public int? TempoServicoMeses { get; set; }

        /// <summary>Tempo total com carteira assinada, em meses.</summary>
        [Required(ErrorMessage = "O tempo de registro é obrigatório.")]
        [Range(0, 600, ErrorMessage = "O tempo de registro deve estar entre 0 e 600 meses.")]
        public int? TempoRegistroMeses { get; set; }

        /// <summary>Reserva ou FGTS disponível (opcional, padrão 0).</summary>
        [Range(typeof(decimal), Min, Max, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "A reserva financeira deve estar entre R$ 0 e R$ 10.000.000.")]
        public decimal ReservaFinanceira { get; set; }

        /// <summary>Financiamento a avaliar (opcional).</summary>
        public ObjetivoFinanciamentoRequestDto? Objetivo { get; set; }
    }
}
