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
    public class SimulacaoController : ControllerBase
    {
        private readonly ISimuladorService _simuladorService;
        private readonly ISimulacaoService _simulacaoService;

        public SimulacaoController(ISimuladorService simuladorService, ISimulacaoService simulacaoService)
        {
            _simuladorService = simuladorService;
            _simulacaoService = simulacaoService;
        }

        [HttpPost]
        public IActionResult Simular(SimulacaoRequestDto request)
        {
            try
            {
                var resultado = _simuladorService.SimularFinanciamento(request);
                return Ok(ApiResponseDto<SimulacaoResponseDto>.Ok(resultado, "Simulação realizada com sucesso."));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponseDto<object>.Fail(ex.Message));
            }
        }

        [Authorize]
        [HttpPost("salvar")]
        public async Task<IActionResult> SimularESalvar(SimulacaoRequestDto request)
        {
            if (!User.TryObterUsuarioId(out var usuarioId))
                return Unauthorized(ApiResponseDto<object>.Fail("Usuário não autenticado."));

            try
            {
                var resultado = await _simulacaoService.SimularESalvarAsync(request, usuarioId);
                return Ok(ApiResponseDto<SimulacaoResponseDto>.Ok(resultado, "Simulação realizada e salva com sucesso."));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponseDto<object>.Fail(ex.Message));
            }
        }

        [Authorize]
        [HttpGet("historico")]
        public async Task<IActionResult> ListarHistorico()
        {
            if (!User.TryObterUsuarioId(out var usuarioId))
                return Unauthorized(ApiResponseDto<object>.Fail("Usuário não autenticado."));

            var historico = await _simulacaoService.ObterHistoricoAsync(usuarioId);
            return Ok(ApiResponseDto<List<SimulacaoHistoricoResponseDto>>.Ok(historico, "Histórico de simulações obtido com sucesso."));
        }

        [Authorize]
        [HttpGet("{id}")]
        public async Task<IActionResult> BuscarSimulacao(int id)
        {
            if (!User.TryObterUsuarioId(out var usuarioId))
                return Unauthorized(ApiResponseDto<object>.Fail("Usuário não autenticado."));

            try
            {
                var detalhes = await _simulacaoService.ObterDetalhesAsync(id, usuarioId);
                if (detalhes == null)
                    return NotFound(ApiResponseDto<object>.Fail("Simulação não encontrada."));

                return Ok(ApiResponseDto<SimulacaoResponseDto>.Ok(detalhes, "Detalhes da simulação obtidos com sucesso."));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponseDto<object>.Fail(ex.Message));
            }
        }
    }
}
