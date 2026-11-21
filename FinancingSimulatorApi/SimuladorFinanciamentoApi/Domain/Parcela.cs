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
    }
}
