using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;

namespace SimuladorFinanciamentoApi.Services
{
    public interface ISimuladorService
    {
        /// <summary>Valida a entrada e resolve os custos (informados ou referência didática), sem calcular o cronograma.</summary>
        ParametrosSimulacao Preparar(SimulacaoRequestDto request);

        /// <summary>Calcula a partir de parâmetros já resolvidos (usado também para reproduzir simulações salvas).</summary>
        SimulacaoResponseDto Simular(ParametrosSimulacao parametros);

        SimulacaoResponseDto SimularFinanciamento(SimulacaoRequestDto request);

        /// <summary>Calcula SAC e Price com os mesmos dados e resume as diferenças.</summary>
        ComparacaoResponseDto Comparar(CompararSimulacaoRequestDto request);

        /// <summary>Simulação reversa: o maior imóvel que cabe numa parcela, em SAC e em Price.</summary>
        ReversaResponseDto SimularReversa(ReversaRequestDto request);

        /// <summary>Quanto se economiza pagando a mais (aporte mensal ou único). Não salva nada.</summary>
        AmortizacaoExtraResponseDto SimularAmortizacaoExtra(AmortizacaoExtraRequestDto request);
    }
}
