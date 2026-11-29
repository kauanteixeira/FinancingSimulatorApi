using System.Text.Json.Serialization;

namespace SimuladorFinanciamentoApi.Domain
{
    public class Parcela
    {
        public int Numero { get; set; }
        public decimal Valor { get; set; }
        public decimal Juros { get; set; }
        public decimal Amortizacao { get; set; }

        /// <summary>Saldo de abertura: antes de abater a amortização desta parcela.</summary>
        public decimal SaldoDevedor { get; set; }

        /// <summary>Saldo depois de pagar esta parcela (aditivo). Na última parcela é exatamente zero.</summary>
        public decimal SaldoAposPagamento { get; set; }

        // Custos adicionais (aditivos): nulos quando a simulação não pediu custos. Seguros e tarifa NÃO abatem o saldo devedor.
        public decimal? SeguroMip { get; set; }
        public decimal? SeguroDfi { get; set; }
        public decimal? TaxaAdministracao { get; set; }

        /// <summary>Parcela + MIP + DFI + taxa de administração.</summary>
        public decimal? EncargoTotal { get; set; }

        // Valores exatos do cronograma (antes do arredondamento de exibição). Só o cálculo do CET usa; ficam fora do JSON.
        [JsonIgnore] public decimal ValorExato { get; set; }
        [JsonIgnore] public decimal SaldoAberturaExato { get; set; }
    }
}
