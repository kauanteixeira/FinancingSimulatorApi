using SimuladorFinanciamentoApi.Domain.Perfil;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Services
{
    /// <summary>O perfil pertence sempre ao usuário do token: não existe operação sobre perfil de outro usuário.</summary>
    public interface IPerfilFinanceiroService
    {
        /// <summary>Calcula a análise sem salvar nada.</summary>
        /// <exception cref="Exceptions.RegraDeNegocioException">Renda zerada ou objetivo inconsistente.</exception>
        AnalisePerfil Analisar(PerfilFinanceiroRequestDto dto);

        /// <exception cref="Exceptions.RecursoNaoEncontradoException">Usuário ainda não salvou perfil.</exception>
        Task<PerfilFinanceiroResponseDto> ObterAsync(int usuarioId);

        /// <summary>Cria ou edita (um perfil por usuário).</summary>
        Task<PerfilFinanceiroResponseDto> SalvarAsync(int usuarioId, PerfilFinanceiroRequestDto dto);

        /// <exception cref="Exceptions.RecursoNaoEncontradoException">Usuário não tem perfil salvo.</exception>
        Task ExcluirAsync(int usuarioId);
    }
}
