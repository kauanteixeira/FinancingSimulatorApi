using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Extensions;
using SimuladorFinanciamentoApi.Validators;

namespace SimuladorFinanciamentoApi.Configuration
{
    public static class AdminInicial
    {
        public static Task CriarAdminInicialAsync(this WebApplication app) =>
            CriarAdminInicialAsync(app.Services, app.Configuration);

        /// <summary>
        /// Cria o primeiro Admin no startup, só se Admin:Email e Admin:Senha existirem na configuração
        /// (User Secrets ou variável de ambiente) e ainda não houver nenhum Admin. Nada é fixo no código.
        /// Se já existir uma conta com esse e-mail, NADA é feito: promover conta existente permitiria que
        /// alguém cadastrasse antes o e-mail do Admin (cadastro é público) e virasse Admin no primeiro boot.
        /// </summary>
        public static async Task CriarAdminInicialAsync(IServiceProvider services, IConfiguration config)
        {
            var email = config["Admin:Email"]?.NormalizarEmail();
            var senha = config["Admin:Senha"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(senha))
                return;

            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("AdminInicial");
            try
            {
                using var scope = services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                if (await context.Usuarios.AnyAsync(u => u.Role == Perfis.Admin))
                    return;

                if (await context.Usuarios.AnyAsync(u => u.Email.ToLower() == email))
                {
                    logger.LogError("Já existe uma conta com o e-mail de Admin:Email. Por segurança ela não é promovida a Admin: use outro e-mail em Admin:Email ou remova essa conta. Admin inicial não criado.");
                    return;
                }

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
                await context.SaveChangesAsync();
                logger.LogInformation("Admin inicial criado");
            }
            catch (Exception ex)
            {
                // Típico: migrations ainda não aplicadas. A API sobe mesmo assim.
                logger.LogError(ex, "Não foi possível criar o Admin inicial. Aplique as migrations e reinicie.");
            }
        }
    }
}
