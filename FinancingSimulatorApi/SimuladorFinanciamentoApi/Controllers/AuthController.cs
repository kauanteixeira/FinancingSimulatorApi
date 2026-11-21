using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Services;

namespace SimuladorFinanciamentoApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ILoginService _loginService;
        private readonly ITokenService _tokenService;

        public AuthController(ILoginService loginService, ITokenService tokenService)
        {
            _loginService = loginService;
            _tokenService = tokenService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequestDto dto)
        {
            var usuario = await _loginService.AutenticarAsync(dto);
            if (usuario == null)
                return Unauthorized(ApiResponseDto<object>.Fail("Credenciais inválidas."));

            var token = _tokenService.GerarToken(usuario);
            return Ok(ApiResponseDto<object>.Ok(new { token }, "Login realizado com sucesso."));
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult Me()
        {
            var me = new MeResponseDto
            {
                UsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
                Nome = User.FindFirstValue(ClaimTypes.Name)!,
                Email = User.FindFirstValue(ClaimTypes.Email)!
            };

            return Ok(ApiResponseDto<MeResponseDto>.Ok(me, "Informações do usuário obtidas com sucesso."));
        }
    }
}
