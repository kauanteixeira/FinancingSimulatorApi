namespace SimuladorFinanciamentoApi.Domain.Perfil
{
    /// <summary>
    /// Parâmetros da análise de perfil (seção "PerfilFinanceiro" do appsettings). Os padrões são regras de mercado
    /// simplificadas, para fins educacionais.
    /// </summary>
    public sealed class ConfiguracaoPerfilFinanceiro
    {
        /// <summary>Parcela até 30% da renda bruta familiar.</summary>
        public decimal PercentualRendaLimiteBanco { get; set; } = 0.30m;

        /// <summary>Parcela até 50% da renda livre.</summary>
        public decimal PercentualRendaLivreLimiteSaudavel { get; set; } = 0.50m;

        // Pesos do score (somam 100).
        public decimal PesoComprometimento { get; set; } = 35m;
        public decimal PesoEndividamento { get; set; } = 20m;
        public decimal PesoEstabilidade { get; set; } = 25m;
        public decimal PesoReserva { get; set; } = 20m;

        // Comprometimento de renda: (despesas + dívidas) / renda líquida. Pontuação máxima até o ideal, zero a partir do limite.
        public decimal ComprometimentoIdeal { get; set; } = 0.40m;
        public decimal ComprometimentoLimite { get; set; } = 0.80m;

        // Endividamento: dívidas / renda bruta.
        public decimal EndividamentoIdeal { get; set; } = 0.10m;
        public decimal EndividamentoLimite { get; set; } = 0.30m;

        // Estabilidade: pontuação máxima a partir destes tempos (em meses).
        public int TempoServicoIdealMeses { get; set; } = 24;
        public int TempoRegistroIdealMeses { get; set; } = 36;

        /// <summary>Reserva em meses de cobertura das despesas e dívidas; pontuação máxima a partir deste valor.</summary>
        public decimal ReservaIdealMeses { get; set; } = 6m;

        // Semáforo: verde de 70 a 100, amarelo de 40 a 69, vermelho abaixo de 40.
        public int ScoreMinimoVerde { get; set; } = 70;
        public int ScoreMinimoAmarelo { get; set; } = 40;

        /// <summary>Maior prazo testado ao procurar um prazo que faça a parcela caber (igual ao máximo das simulações).</summary>
        public int PrazoMaximoPlanoAjusteMeses { get; set; } = 420;

        public void Validar()
        {
            if (PesoComprometimento + PesoEndividamento + PesoEstabilidade + PesoReserva != 100m)
                throw new InvalidOperationException("PerfilFinanceiro: os pesos do score devem somar 100.");
            if (ComprometimentoIdeal >= ComprometimentoLimite || EndividamentoIdeal >= EndividamentoLimite)
                throw new InvalidOperationException("PerfilFinanceiro: o valor ideal deve ser menor que o limite.");
            if (ScoreMinimoAmarelo >= ScoreMinimoVerde)
                throw new InvalidOperationException("PerfilFinanceiro: ScoreMinimoAmarelo deve ser menor que ScoreMinimoVerde.");
            if (TempoServicoIdealMeses <= 0 || TempoRegistroIdealMeses <= 0 || ReservaIdealMeses <= 0)
                throw new InvalidOperationException("PerfilFinanceiro: tempos e reserva ideais devem ser positivos.");
        }
    }
}
