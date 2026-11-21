using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimuladorFinanciamentoApi.Configuration;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Extensions;
using SimuladorFinanciamentoApi.Services;

namespace SimuladorFinanciamentoApi.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class UsuariosController : ApiControllerBase
    {
        private readonly IUsuarioService _usuarioService;

        public UsuariosController(IUsuarioService usuarioService)
        {
            _usuarioService = usuarioService;
        }

        /// <summary>Cadastro público de usuário.</summary>
        [AllowAnonymous]
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponseDto<UsuarioResponseDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> CriarUsuario(CriarUsuarioRequestDto dto)
        {
            var usuarioCriado = await _usuarioService.CriarUsuarioAsync(dto);
            return CreatedAtAction(nameof(ObterUsuarioPorId), new { id = usuarioCriado.Id },
                ApiResponseDto<UsuarioResponseDto>.Ok(usuarioCriado, "Usuário criado com sucesso."));
        }

        /// <summary>Lista todos os usuários. Somente Admin.</summary>
        [Authorize(Policy = Politicas.SomenteAdmin)]
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponseDto<List<UsuarioResponseDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> ListarUsuarios()
        {
            var usuarios = await _usuarioService.ListarUsuariosAsync(Solicitante());
            return Ok(ApiResponseDto<List<UsuarioResponseDto>>.Ok(usuarios, "Usuários listados com sucesso."));
        }

        /// <summary>Obtém um usuário. Usuario só o próprio; Admin qualquer um.</summary>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<UsuarioResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ObterUsuarioPorId(int id)
        {
            var usuario = await _usuarioService.ObterUsuarioPorIdAsync(Solicitante(), id);
            return Ok(ApiResponseDto<UsuarioResponseDto>.Ok(usuario, "Usuário encontrado com sucesso."));
        }

        /// <summary>Atualiza nome e e-mail. Usuario só o próprio; Admin qualquer um. O perfil nunca é alterado por aqui.</summary>
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<UsuarioResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> AtualizarUsuario(int id, AtualizarUsuarioRequestDto dto)
        {
            var usuarioAtualizado = await _usuarioService.AtualizarUsuarioAsync(Solicitante(), id, dto);
            return Ok(ApiResponseDto<UsuarioResponseDto>.Ok(usuarioAtualizado, "Usuário atualizado com sucesso."));
        }

        /// <summary>Remove um usuário. Somente Admin; o último Admin não pode ser removido.</summary>
        [Authorize(Policy = Politicas.SomenteAdmin)]
        [HttpDelete("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeletarUsuario(int id)
        {
            await _usuarioService.DeletarUsuarioAsync(Solicitante(), id);
            return Ok(ApiResponseDto<object>.Ok(null!, "Usuário deletado com sucesso."));
        }
    }
}
