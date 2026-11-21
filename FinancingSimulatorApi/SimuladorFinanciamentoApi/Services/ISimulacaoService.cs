using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Services
{
    public interface ISimulacaoService
    {
        Task<SimulacaoResponseDto> SimularESalvarAsync(SimulacaoRequestDto request, int usuarioId);
        Task<List<SimulacaoHistoricoResponseDto>> ObterHistoricoAsync(int usuarioId);

        /// <summary>Usuario só vê a própria simulação (outra devolve 404); Admin vê qualquer uma.</summary>
        /// <exception cref="Exceptions.RecursoNaoEncontradoException">Inexistente ou de outro usuário.</exception>
        Task<SimulacaoResponseDto> ObterDetalhesAsync(UsuarioAutenticado solicitante, int simulacaoId);

        /// <summary>Somente leitura, de todos os usuários.</summary>
        /// <exception cref="Exceptions.AcessoNegadoException">Solicitante não é Admin.</exception>
        Task<List<SimulacaoAdminResponseDto>> ListarTodasAsync(UsuarioAutenticado solicitante);
    }
}
