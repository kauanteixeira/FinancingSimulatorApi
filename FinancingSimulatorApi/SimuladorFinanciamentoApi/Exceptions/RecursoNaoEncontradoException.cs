namespace SimuladorFinanciamentoApi.Exceptions
{
    /// <summary>Recurso inexistente ou que o usuário não pode ver. Responde 404.</summary>
    public class RecursoNaoEncontradoException : Exception
    {
        public RecursoNaoEncontradoException(string mensagem) : base(mensagem) { }
    }
}
