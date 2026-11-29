namespace SimuladorFinanciamentoApi.Exceptions
{
    /// <summary>Violação de regra de negócio. Responde 400 (mantido para não quebrar o frontend).</summary>
    public class RegraDeNegocioException : Exception
    {
        public RegraDeNegocioException(string mensagem) : base(mensagem) { }
    }
}
