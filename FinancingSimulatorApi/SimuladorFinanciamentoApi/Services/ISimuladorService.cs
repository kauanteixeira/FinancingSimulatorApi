using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Services
{
    public interface ISimuladorService
    {
        SimulacaoResponseDto SimularFinanciamento(SimulacaoRequestDto request);

        /// <summary>Calcula SAC e Price com os mesmos dados e resume as diferenças.</summary>
        ComparacaoResponseDto Comparar(CompararSimulacaoRequestDto request);
    }
}
