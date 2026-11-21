using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;

namespace SimuladorFinanciamentoApi.Services
{
    public class LoginService : ILoginService
    {
        private readonly AppDbContext _context;

        public LoginService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Usuario?> AutenticarAsync(LoginRequestDto dto)
        {
            var usuario = await _context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email.ToLower() == dto.Email);
            if (usuario == null)
                return null;

            return BCrypt.Net.BCrypt.Verify(dto.Senha, usuario.SenhaHash) ? usuario : null;
        }
    }
}
