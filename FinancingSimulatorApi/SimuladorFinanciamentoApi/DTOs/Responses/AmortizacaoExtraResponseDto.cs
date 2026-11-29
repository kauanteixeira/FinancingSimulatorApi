using SimuladorFinanciamentoApi.Domain.Calculo;

namespace SimuladorFinanciamentoApi.DTOs.Responses
{
    public class AmortizacaoExtraResponseDto
    {
        /// <summary>Cronograma sem aportes (o mesmo da simulação normal).</summary>
        public SimulacaoResponseDto Original { get; set; } = null!;

        /// <summary>Cronograma com os aportes. As parcelas trazem amortizacaoExtra e o saldo no fim do mês.</summary>
        public CronogramaComAportes ComAportes { get; set; } = null!;

        public decimal JurosEconomizados { get; set; }
        public int MesesEconomizados { get; set; }
        public int NovoPrazo { get; set; }
        public decimal TotalPagoOriginal { get; set; }

        /// <summary>Parcelas regulares mais todos os aportes.</summary>
        public decimal TotalPagoComAportes { get; set; }

        /// <summary>Primeira parcela depois do primeiro aporte. Só no efeito ReduzirParcela; nulo em ReduzirPrazo.</summary>
        public decimal? NovaParcelaInicial { get; set; }
    }
}
