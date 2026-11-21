using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;

namespace SimuladorFinanciamentoApi.Services
{
    public interface ILoginService
    {
        /// <summary>Retorna o usuário se as credenciais forem válidas; senão, null.</summary>
        Task<Usuario?> AutenticarAsync(LoginRequestDto dto);
    }
}
