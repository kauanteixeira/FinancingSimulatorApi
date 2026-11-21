using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Services
{
    public interface IUsuarioService
    {
        /// <exception cref="Exceptions.ConflitoException">E-mail já cadastrado.</exception>
        Task<UsuarioResponseDto> CriarUsuarioAsync(CriarUsuarioRequestDto dto);
        Task<List<UsuarioResponseDto>> ListarUsuariosAsync();
        /// <exception cref="Exceptions.RecursoNaoEncontradoException">Usuário inexistente.</exception>
        Task<UsuarioResponseDto> ObterUsuarioPorIdAsync(int id);
        /// <exception cref="Exceptions.RecursoNaoEncontradoException">Usuário inexistente.</exception>
        /// <exception cref="Exceptions.ConflitoException">E-mail já usado por outra conta.</exception>
        Task<UsuarioResponseDto> AtualizarUsuarioAsync(int id, AtualizarUsuarioRequestDto dto);
        /// <exception cref="Exceptions.RecursoNaoEncontradoException">Usuário inexistente.</exception>
        Task DeletarUsuarioAsync(int id);
    }
}
