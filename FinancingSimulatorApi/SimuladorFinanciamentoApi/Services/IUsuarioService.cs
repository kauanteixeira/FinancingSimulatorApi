using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Services
{
    /// <summary>
    /// Todas as operações, exceto o cadastro, recebem quem está pedindo (<see cref="UsuarioAutenticado"/>) e checam
    /// a permissão aqui, no serviço, além dos atributos nos controllers. Usuario só mexe na própria conta; Admin em qualquer uma.
    /// </summary>
    public interface IUsuarioService
    {
        /// <summary>Cadastro público: cria sempre com perfil Usuario.</summary>
        /// <exception cref="Exceptions.ConflitoException">E-mail já cadastrado.</exception>
        Task<UsuarioResponseDto> CriarUsuarioAsync(CriarUsuarioRequestDto dto);

        /// <exception cref="Exceptions.AcessoNegadoException">Solicitante não é Admin.</exception>
        Task<List<UsuarioResponseDto>> ListarUsuariosAsync(UsuarioAutenticado solicitante);

        /// <exception cref="Exceptions.AcessoNegadoException">Conta de outro usuário.</exception>
        /// <exception cref="Exceptions.RecursoNaoEncontradoException">Usuário inexistente (só chega aqui para Admin).</exception>
        Task<UsuarioResponseDto> ObterUsuarioPorIdAsync(UsuarioAutenticado solicitante, int id);

        /// <exception cref="Exceptions.AcessoNegadoException">Conta de outro usuário.</exception>
        /// <exception cref="Exceptions.ConflitoException">E-mail já usado por outra conta.</exception>
        Task<UsuarioResponseDto> AtualizarUsuarioAsync(UsuarioAutenticado solicitante, int id, AtualizarUsuarioRequestDto dto);

        /// <exception cref="Exceptions.AcessoNegadoException">Solicitante não é Admin.</exception>
        /// <exception cref="Exceptions.RegraDeNegocioException">Tentativa de remover o último Admin.</exception>
        Task DeletarUsuarioAsync(UsuarioAutenticado solicitante, int id);
    }
}
