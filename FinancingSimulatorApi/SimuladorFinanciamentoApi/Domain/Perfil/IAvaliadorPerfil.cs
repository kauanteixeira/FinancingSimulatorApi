namespace SimuladorFinanciamentoApi.Domain.Perfil
{
    public interface IAvaliadorPerfil
    {
        AnalisePerfil Avaliar(DadosPerfil dados);
    }
}
