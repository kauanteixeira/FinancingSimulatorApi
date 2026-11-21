using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Extensions;
using SimuladorFinanciamentoApi.Services;

namespace SimuladorFinanciamentoApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class SimulacaoController : ControllerBase
    {
        private readonly ISimuladorService _simuladorService;
        private readonly ISimulacaoService _simulacaoService;

        public SimulacaoController(ISimuladorService simuladorService, ISimulacaoService simulacaoService)
        {
            _simuladorService = simuladorService;
            _simulacaoService = simulacaoService;
        }

        /// <summary>Simula um financiamento (SAC ou PRICE) sem salvar. Aberto a anônimos.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponseDto<SimulacaoResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        public IActionResult Simular(SimulacaoRequestDto request)
        {
            var resultado = _simuladorService.SimularFinanciamento(request);
            return Ok(ApiResponseDto<SimulacaoResponseDto>.Ok(resultado, "Simulação realizada com sucesso."));
        }

        /// <summary>Simula e salva no histórico do usuário autenticado.</summary>
        [Authorize]
        [HttpPost("salvar")]
        [ProducesResponseType(typeof(ApiResponseDto<SimulacaoResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> SimularESalvar(SimulacaoRequestDto request)
        {
            if (!User.TryObterUsuarioId(out var usuarioId))
                return Unauthorized(ApiResponseDto<object>.Fail("Usuário não autenticado."));

            var resultado = await _simulacaoService.SimularESalvarAsync(request, usuarioId);
            return Ok(ApiResponseDto<SimulacaoResponseDto>.Ok(resultado, "Simulação realizada e salva com sucesso."));
        }

        /// <summary>Histórico de simulações do usuário autenticado.</summary>
        [Authorize]
        [HttpGet("historico")]
        [ProducesResponseType(typeof(ApiResponseDto<List<SimulacaoHistoricoResponseDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> ListarHistorico()
        {
            if (!User.TryObterUsuarioId(out var usuarioId))
                return Unauthorized(ApiResponseDto<object>.Fail("Usuário não autenticado."));

            var historico = await _simulacaoService.ObterHistoricoAsync(usuarioId);
            return Ok(ApiResponseDto<List<SimulacaoHistoricoResponseDto>>.Ok(historico, "Histórico de simulações obtido com sucesso."));
        }

        /// <summary>Detalhes (parcelas) de uma simulação salva. Só a do próprio usuário; outra devolve 404.</summary>
        [Authorize]
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<SimulacaoResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> BuscarSimulacao(int id)
        {
            if (!User.TryObterUsuarioId(out var usuarioId))
                return Unauthorized(ApiResponseDto<object>.Fail("Usuário não autenticado."));

            var detalhes = await _simulacaoService.ObterDetalhesAsync(id, usuarioId);
            return Ok(ApiResponseDto<SimulacaoResponseDto>.Ok(detalhes, "Detalhes da simulação obtidos com sucesso."));
        }
    }
}
