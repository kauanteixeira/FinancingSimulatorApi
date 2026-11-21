using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Services
{
    public interface ISimuladorService
    {
        SimulacaoResponseDto SimularFinanciamento(SimulacaoRequestDto request);
    }
}
