using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Services
{
    public interface ISimulacaoService
    {
        Task<SimulacaoResponseDto> SimularESalvarAsync(SimulacaoRequestDto request, int usuarioId);
        Task<List<SimulacaoHistoricoResponseDto>> ObterHistoricoAsync(int usuarioId);
        Task<SimulacaoResponseDto?> ObterDetalhesAsync(int simulacaoId, int usuarioId);
    }
}
