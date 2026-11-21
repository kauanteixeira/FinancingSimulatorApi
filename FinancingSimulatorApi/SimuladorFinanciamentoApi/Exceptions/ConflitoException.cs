namespace SimuladorFinanciamentoApi.Exceptions
{
    /// <summary>Conflito com o estado atual (ex.: e-mail já cadastrado). Responde 409.</summary>
    public class ConflitoException : Exception
    {
        public ConflitoException(string mensagem) : base(mensagem) { }
    }
}
