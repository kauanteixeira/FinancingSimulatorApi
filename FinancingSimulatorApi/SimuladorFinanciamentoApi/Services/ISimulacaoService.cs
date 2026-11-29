using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Services
{
    public interface ISimulacaoService
    {
        /// <summary>Simula e salva. Seguro contra requisições simultâneas na última vaga do limite por usuário.</summary>
        /// <exception cref="Exceptions.ConflitoException">Usuário já tem o máximo de simulações salvas.</exception>
        Task<SimulacaoResponseDto> SimularESalvarAsync(SimulacaoRequestDto request, int usuarioId);
        Task<List<SimulacaoHistoricoResponseDto>> ObterHistoricoAsync(int usuarioId);

        /// <summary>Usuario só vê a própria simulação (outra devolve 404); Admin vê qualquer uma.</summary>
        /// <exception cref="Exceptions.RecursoNaoEncontradoException">Inexistente ou de outro usuário.</exception>
        Task<SimulacaoResponseDto> ObterDetalhesAsync(UsuarioAutenticado solicitante, int simulacaoId);

        /// <summary>Somente leitura, de todos os usuários.</summary>
        /// <exception cref="Exceptions.AcessoNegadoException">Solicitante não é Admin.</exception>
        Task<List<SimulacaoAdminResponseDto>> ListarTodasAsync(UsuarioAutenticado solicitante);

        /// <summary>O dono exclui a própria simulação; Admin exclui qualquer uma.</summary>
        /// <exception cref="Exceptions.RecursoNaoEncontradoException">Simulação inexistente.</exception>
        /// <exception cref="Exceptions.AcessoNegadoException">Simulação de outro usuário e solicitante não é Admin.</exception>
        Task ExcluirAsync(UsuarioAutenticado solicitante, int simulacaoId);

        /// <summary>Compara 2 ou 3 simulações salvas do próprio usuário.</summary>
        /// <exception cref="Exceptions.RegraDeNegocioException">Quantidade fora de 2 a 3 ou ids repetidos.</exception>
        /// <exception cref="Exceptions.RecursoNaoEncontradoException">Algum id não existe.</exception>
        /// <exception cref="Exceptions.AcessoNegadoException">Algum id é de outro usuário.</exception>
        Task<ComparacaoSalvasResponseDto> CompararSalvasAsync(int usuarioId, CompararSalvasRequestDto request);
    }
}
