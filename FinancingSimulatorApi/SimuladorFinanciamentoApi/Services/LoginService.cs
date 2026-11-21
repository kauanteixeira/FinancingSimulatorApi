using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;

namespace SimuladorFinanciamentoApi.Services
{
    public class LoginService : ILoginService
    {
        // Hash descartável: quando o e-mail não existe, verificamos a senha contra ele para o tempo
        // de resposta ser parecido e não revelar quais e-mails estão cadastrados.
        private static readonly string HashFalso = BCrypt.Net.BCrypt.HashPassword("senha-descartavel-sem-uso");

        private readonly AppDbContext _context;
        private readonly ILogger<LoginService> _logger;

        public LoginService(AppDbContext context, ILogger<LoginService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<Usuario?> AutenticarAsync(LoginRequestDto dto)
        {
            var usuario = await _context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email.ToLower() == dto.Email);

            var senhaValida = BCrypt.Net.BCrypt.Verify(dto.Senha, usuario?.SenhaHash ?? HashFalso);
            if (usuario == null || !senhaValida)
            {
                _logger.LogWarning("Falha de login"); // sem e-mail nem senha no log
                return null;
            }

            _logger.LogInformation("Login do usuário {UsuarioId}", usuario.Id);
            return usuario;
        }
    }
}
