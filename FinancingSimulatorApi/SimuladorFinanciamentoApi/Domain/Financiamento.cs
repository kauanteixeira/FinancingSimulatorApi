namespace SimuladorFinanciamentoApi.Domain
{
    public class Financiamento
    {
        public decimal ValorImovel { get; set; }
        public decimal ValorEntrada { get; set; }

        /// <summary>Taxa em percentual ao mês (1 = 1% a.m.).</summary>
        public decimal TaxaJuros { get; set; }
        public int PrazoFinanciamento { get; set; }
        public TipoFinanciamento Tipo { get; set; }

        public decimal ValorFinanciado => ValorImovel - ValorEntrada;

        /// <summary>Taxa mensal em fração (0,01 = 1% a.m.).</summary>
        public decimal TaxaMensal => TaxaJuros / 100m;

        public static ResumoFinanciamento CalcularTotais(IEnumerable<Parcela> parcelas)
        {
            var resumo = new ResumoFinanciamento();

            foreach (var p in parcelas)
            {
                resumo.TotalPago += p.Valor;
                resumo.TotalJuros += p.Juros;
                resumo.TotalAmortizado += p.Amortizacao;
            }

            return resumo;
        }
    }
}
