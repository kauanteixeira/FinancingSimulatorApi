using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimuladorFinanciamentoApi.Domain.Perfil;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Services;

namespace SimuladorFinanciamentoApi.Controllers
{
    /// <summary>
    /// Perfil financeiro do usuário logado. O dono é sempre o usuário do token: nenhuma rota recebe Id de usuário,
    /// então não há como ler ou alterar o perfil de outra pessoa (nem Admin tem rota para isso).
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class PerfilController : ApiControllerBase
    {
        private readonly IPerfilFinanceiroService _service;

        public PerfilController(IPerfilFinanceiroService service)
        {
            _service = service;
        }

        /// <summary>Calcula a capacidade de pagamento e o score, sem salvar nada.</summary>
        [HttpPost("analisar")]
        [ProducesResponseType(typeof(ApiResponseDto<AnalisePerfil>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public IActionResult Analisar(PerfilFinanceiroRequestDto dto)
        {
            Solicitante(); // exige token com Id válido
            return Ok(ApiResponseDto<AnalisePerfil>.Ok(_service.Analisar(dto), "Análise realizada com sucesso."));
        }

        /// <summary>Perfil salvo do usuário logado (404 se ainda não houver).</summary>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponseDto<PerfilFinanceiroResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Obter()
        {
            var perfil = await _service.ObterAsync(Solicitante().Id);
            return Ok(ApiResponseDto<PerfilFinanceiroResponseDto>.Ok(perfil, "Perfil obtido com sucesso."));
        }

        /// <summary>Cria ou edita o perfil salvo (um por usuário).</summary>
        [HttpPut]
        [ProducesResponseType(typeof(ApiResponseDto<PerfilFinanceiroResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Salvar(PerfilFinanceiroRequestDto dto)
        {
            var perfil = await _service.SalvarAsync(Solicitante().Id, dto);
            return Ok(ApiResponseDto<PerfilFinanceiroResponseDto>.Ok(perfil, "Perfil salvo com sucesso."));
        }

        /// <summary>Apaga o perfil salvo.</summary>
        [HttpDelete]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Excluir()
        {
            await _service.ExcluirAsync(Solicitante().Id);
            return Ok(ApiResponseDto<object>.Ok(null!, "Perfil apagado com sucesso."));
        }
    }
}
