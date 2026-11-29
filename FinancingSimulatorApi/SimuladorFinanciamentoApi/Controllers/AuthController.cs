using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SimuladorFinanciamentoApi.Configuration;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Services;

namespace SimuladorFinanciamentoApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class AuthController : ApiControllerBase
    {
        private readonly ILoginService _loginService;
        private readonly ITokenService _tokenService;

        public AuthController(ILoginService loginService, ITokenService tokenService)
        {
            _loginService = loginService;
            _tokenService = tokenService;
        }

        /// <summary>Autentica e devolve o token JWT.</summary>
        [HttpPost("login")]
        [EnableRateLimiting(RateLimitingOptions.PoliticaLogin)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> Login(LoginRequestDto dto)
        {
            var usuario = await _loginService.AutenticarAsync(dto);
            if (usuario == null)
                return Unauthorized(ApiResponseDto<object>.Fail("Credenciais inválidas."));

            var token = _tokenService.GerarToken(usuario);
            return Ok(ApiResponseDto<object>.Ok(new { token }, "Login realizado com sucesso."));
        }

        /// <summary>Dados do usuário autenticado (lidos do token).</summary>
        [Authorize]
        [HttpGet("me")]
        [ProducesResponseType(typeof(ApiResponseDto<MeResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public IActionResult Me()
        {
            var me = new MeResponseDto
            {
                UsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
                Nome = User.FindFirstValue(ClaimTypes.Name)!,
                Email = User.FindFirstValue(ClaimTypes.Email)!,
                Role = Solicitante().Role
            };

            return Ok(ApiResponseDto<MeResponseDto>.Ok(me, "Informações do usuário obtidas com sucesso."));
        }
    }
}
