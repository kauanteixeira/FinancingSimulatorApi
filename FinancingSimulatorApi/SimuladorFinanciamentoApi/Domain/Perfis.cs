namespace SimuladorFinanciamentoApi.Domain
{
    /// <summary>Perfis (roles) existentes. Persistidos como texto na coluna Role e no claim do token.</summary>
    public static class Perfis
    {
        public const string Admin = "Admin";
        public const string Usuario = "Usuario";
    }
}
