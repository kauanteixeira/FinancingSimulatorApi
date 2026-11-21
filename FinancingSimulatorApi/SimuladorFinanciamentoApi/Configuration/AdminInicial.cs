using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Extensions;
using SimuladorFinanciamentoApi.Validators;

namespace SimuladorFinanciamentoApi.Configuration
{
    public static class AdminInicial
    {
        /// <summary>
        /// Cria o primeiro Admin no startup, só se Admin:Email e Admin:Senha existirem na configuração
        /// (User Secrets ou variável de ambiente) e ainda não houver nenhum Admin. Nada é fixo no código.
        /// Se o e-mail já pertencer a uma conta comum, essa conta é promovida (a senha dela não muda).
        /// </summary>
        public static async Task CriarAdminInicialAsync(this WebApplication app)
        {
            var config = app.Configuration;
            var email = config["Admin:Email"]?.NormalizarEmail();
            var senha = config["Admin:Senha"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(senha))
                return;

            var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("AdminInicial");
            try
            {
                using var scope = app.Services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                if (await context.Usuarios.AnyAsync(u => u.Role == Perfis.Admin))
                    return;

                var existente = await context.Usuarios.FirstOrDefaultAsync(u => u.Email.ToLower() == email);
                if (existente != null)
                {
                    existente.Role = Perfis.Admin;
                    logger.LogInformation("Conta existente {UsuarioId} promovida a Admin pela configuração", existente.Id);
                }
                else
                {
                    if (!SenhaForteAttribute.EhValida(senha))
                    {
                        logger.LogError("Admin:Senha não atende à política de senha forte. Admin inicial não criado.");
                        return;
                    }

                    context.Usuarios.Add(new Usuario
                    {
                        Nome = config["Admin:Nome"] is { Length: > 0 } nome ? nome : "Administrador",
                        Email = email,
                        SenhaHash = BCrypt.Net.BCrypt.HashPassword(senha),
                        Role = Perfis.Admin
                    });
                    logger.LogInformation("Admin inicial criado");
                }

                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Típico: migrations ainda não aplicadas. A API sobe mesmo assim.
                logger.LogError(ex, "Não foi possível criar o Admin inicial. Aplique as migrations e reinicie.");
            }
        }
    }
}
