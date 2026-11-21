namespace SimuladorFinanciamentoApi.Domain
{
    /// <summary>Quem está fazendo a requisição (lido do token). Os serviços usam isto para checar o dono do recurso.</summary>
    public sealed record UsuarioAutenticado(int Id, string Role)
    {
        public bool EhAdmin => Role == Perfis.Admin;
    }
}
