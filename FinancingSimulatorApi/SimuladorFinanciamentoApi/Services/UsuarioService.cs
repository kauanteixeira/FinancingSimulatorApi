using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Exceptions;

namespace SimuladorFinanciamentoApi.Services
{
    public class UsuarioService : IUsuarioService
    {
        private const string MensagemUsuarioNaoEncontrado = "Usuário não encontrado.";
        private const string MensagemEmailEmUso = "Este e-mail já está cadastrado.";

        private readonly AppDbContext _context;
        private readonly ILogger<UsuarioService> _logger;

        public UsuarioService(AppDbContext context, ILogger<UsuarioService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<UsuarioResponseDto> CriarUsuarioAsync(CriarUsuarioRequestDto dto)
        {
            if (await EmailEmUsoAsync(dto.Email, ignorarUsuarioId: null))
                throw new ConflitoException(MensagemEmailEmUso);

            var usuario = new Usuario
            {
                Nome = dto.Nome.Trim(),
                Email = dto.Email,
                SenhaHash = BCrypt.Net.BCrypt.HashPassword(dto.Senha)
            };

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Usuário {UsuarioId} criado", usuario.Id);
            return ParaResponse(usuario);
        }

        public async Task<List<UsuarioResponseDto>> ListarUsuariosAsync()
        {
            return await _context.Usuarios
                .AsNoTracking()
                .Select(u => new UsuarioResponseDto { Id = u.Id, Nome = u.Nome, Email = u.Email })
                .ToListAsync();
        }

        public async Task<UsuarioResponseDto> ObterUsuarioPorIdAsync(int id)
        {
            var usuario = await _context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id)
                ?? throw new RecursoNaoEncontradoException(MensagemUsuarioNaoEncontrado);

            return ParaResponse(usuario);
        }

        public async Task<UsuarioResponseDto> AtualizarUsuarioAsync(int id, AtualizarUsuarioRequestDto dto)
        {
            var usuario = await _context.Usuarios.FindAsync(id)
                ?? throw new RecursoNaoEncontradoException(MensagemUsuarioNaoEncontrado);

            if (await EmailEmUsoAsync(dto.Email, ignorarUsuarioId: id))
                throw new ConflitoException(MensagemEmailEmUso);

            usuario.Nome = dto.Nome.Trim();
            usuario.Email = dto.Email;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Usuário {UsuarioId} atualizado", id);
            return ParaResponse(usuario);
        }

        public async Task DeletarUsuarioAsync(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id)
                ?? throw new RecursoNaoEncontradoException(MensagemUsuarioNaoEncontrado);

            _context.Usuarios.Remove(usuario);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Usuário {UsuarioId} removido", id);
        }

        // Compara em minúsculas: contas antigas podem ter e-mail com maiúsculas no banco.
        private Task<bool> EmailEmUsoAsync(string emailNormalizado, int? ignorarUsuarioId) =>
            _context.Usuarios.AnyAsync(u => u.Email.ToLower() == emailNormalizado && u.Id != ignorarUsuarioId);

        private static UsuarioResponseDto ParaResponse(Usuario usuario) =>
            new() { Id = usuario.Id, Nome = usuario.Nome, Email = usuario.Email };
    }
}
