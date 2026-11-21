using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Services
{
    public interface IUsuarioService
    {
        Task<UsuarioResponseDto> CriarUsuarioAsync(CriarUsuarioRequestDto dto);
        Task<List<UsuarioResponseDto>> ListarUsuariosAsync();
        Task<UsuarioResponseDto?> ObterUsuarioPorIdAsync(int id);
        Task<UsuarioResponseDto?> AtualizarUsuarioAsync(int id, AtualizarUsuarioRequestDto dto);
        Task<bool> DeletarUsuarioAsync(int id);
    }
}
