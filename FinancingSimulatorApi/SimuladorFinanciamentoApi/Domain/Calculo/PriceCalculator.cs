namespace SimuladorFinanciamentoApi.Domain.Calculo
{
    /// <summary>Tabela Price: parcela fixa (PMT) com juros compostos.</summary>
    public class PriceCalculator : ISistemaAmortizacao
    {
        public TipoFinanciamento Tipo => TipoFinanciamento.Price;

        public List<Parcela> CalcularParcelas(decimal valorFinanciado, decimal taxaMensal, int prazoMeses)
        {
            var parcelas = new List<Parcela>(prazoMeses);

            var parcelaExata = MatematicaFinanceira.ParcelaFixaPrice(valorFinanciado, taxaMensal, prazoMeses);
            var saldoExato = valorFinanciado;

            for (int mes = 1; mes <= prazoMeses; mes++)
            {
                var jurosExatos = saldoExato * taxaMensal;
                var proximoSaldoExato = mes == prazoMeses ? 0m : saldoExato - (parcelaExata - jurosExatos);
                parcelas.Add(MatematicaFinanceira.MontarParcela(mes, saldoExato, proximoSaldoExato, jurosExatos));
                saldoExato = proximoSaldoExato;
            }

            return parcelas;
        }

        public decimal AmortizacaoExataDoMes(decimal saldoAbertura, decimal valorFinanciado, decimal taxaMensal, int prazoMeses, int mes) =>
            MatematicaFinanceira.ParcelaFixaPrice(valorFinanciado, taxaMensal, prazoMeses) - saldoAbertura * taxaMensal;
    }
}
