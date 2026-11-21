using SimuladorFinanciamentoApi.Domain;

namespace SimuladorFinanciamentoApi.Services
{
    public interface ITokenService
    {
        string GerarToken(Usuario usuario);
    }
}
