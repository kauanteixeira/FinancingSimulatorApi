using SimuladorFinanciamentoApi.Domain.Calculo;

namespace SimuladorFinanciamentoApi.DTOs.Responses
{
    public class ComparacaoResponseDto
    {
        public SimulacaoResponseDto Sac { get; set; } = null!;
        public SimulacaoResponseDto Price { get; set; } = null!;
        public ResumoComparacao Resumo { get; set; } = null!;
    }
}
