using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Custos;

namespace SimuladorFinanciamentoApi.DTOs.Responses
{
    public class SimulacaoResponseDto
    {
        public decimal TotalPago { get; set; }
        public decimal TotalJuros { get; set; }
        public decimal TotalAmortizado { get; set; }
        /// <summary>Parcela real e CET. Nulo quando a simulação não pediu custos.</summary>
        public ResultadoCustos? Custos { get; set; }
        public List<Parcela> Parcelas { get; set; } = new List<Parcela>();
    }
}