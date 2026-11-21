namespace SimuladorFinanciamentoApi.Configuration
{
    /// <summary>Limites configuráveis (seção "LimitesSimulacao" do appsettings). As faixas de entrada ficam em <see cref="LimitesSimulacao"/>.</summary>
    public sealed class LimitesSimulacaoConfig
    {
        /// <summary>Simulações salvas por usuário. Ao passar disso, salvar responde 409.</summary>
        public int MaximoSimulacoesSalvasPorUsuario { get; set; } = 5;

        /// <summary>Quantas simulações salvas podem ser comparadas de uma vez.</summary>
        public int MinimoSimulacoesNaComparacao { get; set; } = 2;
        public int MaximoSimulacoesNaComparacao { get; set; } = 3;

        public void Validar()
        {
            if (MaximoSimulacoesSalvasPorUsuario < 1)
                throw new InvalidOperationException("LimitesSimulacao: MaximoSimulacoesSalvasPorUsuario deve ser pelo menos 1.");
            if (MinimoSimulacoesNaComparacao < 2 || MaximoSimulacoesNaComparacao < MinimoSimulacoesNaComparacao)
                throw new InvalidOperationException("LimitesSimulacao: a comparação exige no mínimo 2 simulações e o máximo não pode ser menor que o mínimo.");
        }
    }
}
