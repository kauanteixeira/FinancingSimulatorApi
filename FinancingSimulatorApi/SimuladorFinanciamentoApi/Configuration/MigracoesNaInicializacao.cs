using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Data;

namespace SimuladorFinanciamentoApi.Configuration
{
    public static class MigracoesNaInicializacao
    {
        /// <summary>
        /// Aplica as migrations pendentes ao subir, se Banco:AplicarMigrationsNaInicializacao for true.
        /// Sem tratamento de exceção de propósito: se o banco não puder ser migrado, a API não deve subir.
        /// Bancos não relacionais (InMemory dos testes) não têm migrations e são ignorados.
        /// </summary>
        public static async Task AplicarMigrationsAsync(this WebApplication app)
        {
            if (!app.Configuration.GetValue<bool>("Banco:AplicarMigrationsNaInicializacao"))
                return;

            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (!db.Database.IsRelational())
                return;

            var pendentes = (await db.Database.GetPendingMigrationsAsync()).Count();
            await db.Database.MigrateAsync();
            app.Logger.LogInformation("Migrations aplicadas na inicialização: {Quantidade}", pendentes);
        }
    }
}
