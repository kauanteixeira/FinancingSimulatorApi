using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SimuladorFinanciamentoApi.Configuration;
using SimuladorFinanciamentoApi.Domain.Custos;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ReferenciasController : ControllerBase
    {
        private readonly ReferenciasDidaticas _referencias;

        public ReferenciasController(ReferenciasDidaticas referencias)
        {
            _referencias = referencias;
        }

        /// <summary>Valores de referência didática dos custos adicionais, para o front pré-preencher. Aberto a anônimos.</summary>
        [HttpGet("custos")]
        [EnableRateLimiting(RateLimitingOptions.PoliticaSimulacao)]
        [ProducesResponseType(typeof(ApiResponseDto<ReferenciasCustosResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status429TooManyRequests)]
        public IActionResult Custos()
        {
            var dto = new ReferenciasCustosResponseDto
            {
                MipPercentualMensal = _referencias.MipPercentualMensal,
                DfiPercentualMensal = _referencias.DfiPercentualMensal,
                TaxaAdministracaoMensal = _referencias.TaxaAdministracaoMensal,
                ItbiPercentual = _referencias.ItbiPercentual,
                RegistroPercentual = _referencias.RegistroPercentual,
                Avaliacao = _referencias.Avaliacao,
                Rotulo = ReferenciasDidaticas.Rotulo
            };
            return Ok(ApiResponseDto<ReferenciasCustosResponseDto>.Ok(dto, "Referências didáticas obtidas com sucesso."));
        }
    }
}
