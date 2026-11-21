namespace SimuladorFinanciamentoApi.Exceptions
{
    /// <summary>Usuário autenticado sem permissão para o recurso. Responde 403.</summary>
    public class AcessoNegadoException : Exception
    {
        public AcessoNegadoException(string mensagem = "Você não tem permissão para acessar este recurso.") : base(mensagem) { }
    }
}
