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
    public class SimulacaoController : ApiControllerBase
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
        [EnableRateLimiting(RateLimitingOptions.PoliticaSimulacao)]
        [ProducesResponseType(typeof(ApiResponseDto<SimulacaoResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status429TooManyRequests)]
        public IActionResult Simular(SimulacaoRequestDto request)
        {
            var resultado = _simuladorService.SimularFinanciamento(request);
            return Ok(ApiResponseDto<SimulacaoResponseDto>.Ok(resultado, "Simulação realizada com sucesso."));
        }

        /// <summary>Compara SAC e Price com os mesmos dados (sem salvar). Aberto a anônimos.</summary>
        [HttpPost("comparar")]
        [EnableRateLimiting(RateLimitingOptions.PoliticaSimulacao)]
        [ProducesResponseType(typeof(ApiResponseDto<ComparacaoResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status429TooManyRequests)]
        public IActionResult Comparar(CompararSimulacaoRequestDto request)
        {
            var resultado = _simuladorService.Comparar(request);
            return Ok(ApiResponseDto<ComparacaoResponseDto>.Ok(resultado, "Comparação realizada com sucesso."));
        }

        /// <summary>
        /// Simulação reversa: dado o valor de parcela que o usuário aguenta, informa o maior imóvel que cabe, em SAC e em Price.
        /// Aberto a anônimos.
        /// </summary>
        [HttpPost("reversa")]
        [EnableRateLimiting(RateLimitingOptions.PoliticaSimulacao)]
        [ProducesResponseType(typeof(ApiResponseDto<ReversaResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status429TooManyRequests)]
        public IActionResult Reversa(ReversaRequestDto request)
        {
            var resultado = _simuladorService.SimularReversa(request);
            return Ok(ApiResponseDto<ReversaResponseDto>.Ok(resultado, "Simulação reversa realizada com sucesso."));
        }

        /// <summary>
        /// Amortização extra: mostra quanto se economiza em juros e meses pagando a mais (aporte mensal ou único,
        /// reduzindo o prazo ou a parcela). Aberto a anônimos; não salva nada.
        /// </summary>
        [HttpPost("amortizacao-extra")]
        [EnableRateLimiting(RateLimitingOptions.PoliticaSimulacao)]
        [ProducesResponseType(typeof(ApiResponseDto<AmortizacaoExtraResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status429TooManyRequests)]
        public IActionResult AmortizacaoExtra(AmortizacaoExtraRequestDto request)
        {
            var resultado = _simuladorService.SimularAmortizacaoExtra(request);
            return Ok(ApiResponseDto<AmortizacaoExtraResponseDto>.Ok(resultado, "Amortização extra calculada com sucesso."));
        }

        /// <summary>Simula e salva no histórico do usuário autenticado.</summary>
        [Authorize]
        [HttpPost("salvar")]
        [ProducesResponseType(typeof(ApiResponseDto<SimulacaoResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> SimularESalvar(SimulacaoRequestDto request)
        {
            var resultado = await _simulacaoService.SimularESalvarAsync(request, Solicitante().Id);
            return Ok(ApiResponseDto<SimulacaoResponseDto>.Ok(resultado, "Simulação realizada e salva com sucesso."));
        }

        /// <summary>Histórico de simulações do usuário autenticado (sempre só as próprias, inclusive para Admin).</summary>
        [Authorize]
        [HttpGet("historico")]
        [ProducesResponseType(typeof(ApiResponseDto<List<SimulacaoHistoricoResponseDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> ListarHistorico()
        {
            var historico = await _simulacaoService.ObterHistoricoAsync(Solicitante().Id);
            return Ok(ApiResponseDto<List<SimulacaoHistoricoResponseDto>>.Ok(historico, "Histórico de simulações obtido com sucesso."));
        }

        /// <summary>Todas as simulações de todos os usuários, somente leitura. Somente Admin.</summary>
        [Authorize(Policy = Politicas.SomenteAdmin)]
        [HttpGet("todas")]
        [ProducesResponseType(typeof(ApiResponseDto<List<SimulacaoAdminResponseDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> ListarTodas()
        {
            var todas = await _simulacaoService.ListarTodasAsync(Solicitante());
            return Ok(ApiResponseDto<List<SimulacaoAdminResponseDto>>.Ok(todas, "Simulações listadas com sucesso."));
        }

        /// <summary>Detalhes (parcelas) de uma simulação salva. Usuario só a própria (outra devolve 404); Admin qualquer uma.</summary>
        [Authorize]
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<SimulacaoResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> BuscarSimulacao(int id)
        {
            var detalhes = await _simulacaoService.ObterDetalhesAsync(Solicitante(), id);
            return Ok(ApiResponseDto<SimulacaoResponseDto>.Ok(detalhes, "Detalhes da simulação obtidos com sucesso."));
        }

        /// <summary>Exclui uma simulação salva. O dono exclui a própria; Admin exclui qualquer uma.</summary>
        [Authorize]
        [HttpDelete("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Excluir(int id)
        {
            await _simulacaoService.ExcluirAsync(Solicitante(), id);
            return Ok(ApiResponseDto<object>.Ok(null!, "Simulação excluída com sucesso."));
        }

        /// <summary>Compara de 2 a 3 simulações salvas do usuário logado.</summary>
        [Authorize]
        [HttpPost("comparar-salvas")]
        [ProducesResponseType(typeof(ApiResponseDto<ComparacaoSalvasResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CompararSalvas(CompararSalvasRequestDto request)
        {
            var resultado = await _simulacaoService.CompararSalvasAsync(Solicitante().Id, request);
            return Ok(ApiResponseDto<ComparacaoSalvasResponseDto>.Ok(resultado, "Comparação realizada com sucesso."));
        }
    }
}
