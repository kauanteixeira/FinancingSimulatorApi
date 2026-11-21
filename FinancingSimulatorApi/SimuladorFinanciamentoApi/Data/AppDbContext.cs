using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Domain;

namespace SimuladorFinanciamentoApi.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Simulacao> Simulacoes { get; set; }
        public DbSet<PerfilFinanceiro> PerfisFinanceiros { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Usuario>(e =>
            {
                e.Property(u => u.Nome).HasMaxLength(100).IsRequired();
                e.Property(u => u.Email).HasMaxLength(254).IsRequired();
                e.Property(u => u.Role).HasMaxLength(20).IsRequired().HasDefaultValue(Perfis.Usuario);
                e.Property(u => u.SenhaHash).HasMaxLength(100).IsRequired(); // hash BCrypt tem 60 caracteres

                // Rede de proteção contra cadastro duplicado concorrente. A checagem sem diferenciar
                // maiúsculas/minúsculas fica no UsuarioService (contas antigas podem ter e-mail com maiúsculas).
                e.HasIndex(u => u.Email).IsUnique();
            });

            modelBuilder.Entity<Simulacao>(e =>
            {
                e.Property(s => s.ValorImovel).HasPrecision(18, 2);
                e.Property(s => s.ValorEntrada).HasPrecision(18, 2);
                e.Property(s => s.TaxaJuros).HasPrecision(9, 4); // percentual ao mês
                e.Property(s => s.SistemaAmortizacao).HasMaxLength(10).IsRequired();
                e.Property(s => s.ParametrosJson).HasColumnType("jsonb");
                e.Property(s => s.VersaoCalculo).HasDefaultValue(VersoesCalculo.Legado); // linhas existentes viram versão 1

                // Apagar um usuário apaga as simulações dele (cascata). É o comportamento desde a primeira
                // migration; mantido porque simulação sem dono não tem utilidade.
                e.HasOne(s => s.Usuario)
                    .WithMany(u => u.Simulacoes)
                    .HasForeignKey(s => s.UsuarioId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasIndex(s => s.UsuarioId);
            });

            modelBuilder.Entity<PerfilFinanceiro>(e =>
            {
                foreach (var propriedade in new[] { nameof(PerfilFinanceiro.RendaBruta), nameof(PerfilFinanceiro.RendaLiquida), nameof(PerfilFinanceiro.RendaAdicional),
                             nameof(PerfilFinanceiro.DespesasFixas), nameof(PerfilFinanceiro.ParcelasDividas), nameof(PerfilFinanceiro.ReservaFinanceira),
                             nameof(PerfilFinanceiro.ObjetivoValorImovel), nameof(PerfilFinanceiro.ObjetivoValorEntrada) })
                    e.Property(propriedade).HasPrecision(18, 2);
                e.Property(p => p.ObjetivoTaxaJuros).HasPrecision(9, 4);

                // Um perfil por usuário; apagar o usuário apaga o perfil (LGPD: nada de dado pessoal órfão).
                e.HasIndex(p => p.UsuarioId).IsUnique();
                e.HasOne(p => p.Usuario)
                    .WithOne(u => u.PerfilFinanceiro)
                    .HasForeignKey<PerfilFinanceiro>(p => p.UsuarioId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
