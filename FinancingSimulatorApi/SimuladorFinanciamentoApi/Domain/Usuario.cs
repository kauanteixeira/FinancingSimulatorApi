namespace SimuladorFinanciamentoApi.Domain
{
    public class Usuario
    {
        public int Id { get; set; }
        public string Nome { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string SenhaHash { get; set; } = null!;

        /// <summary>Perfil: <see cref="Perfis.Admin"/> ou <see cref="Perfis.Usuario"/> (padrão).</summary>
        public string Role { get; set; } = Perfis.Usuario;

        public List<Simulacao> Simulacoes { get; set; } = new();

        public PerfilFinanceiro? PerfilFinanceiro { get; set; }
    }
}
