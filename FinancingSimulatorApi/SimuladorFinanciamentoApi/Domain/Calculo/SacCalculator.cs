namespace SimuladorFinanciamentoApi.Domain.Calculo
{
    /// <summary>Sistema de Amortização Constante: amortização fixa e juros sobre o saldo.</summary>
    public class SacCalculator : ISistemaAmortizacao
    {
        public TipoFinanciamento Tipo => TipoFinanciamento.Sac;

        public List<Parcela> CalcularParcelas(decimal valorFinanciado, decimal taxaMensal, int prazoMeses)
        {
            var parcelas = new List<Parcela>(prazoMeses);
            var amortizacaoExata = valorFinanciado / prazoMeses;
            var saldoExato = valorFinanciado;

            for (int mes = 1; mes <= prazoMeses; mes++)
            {
                var proximoSaldoExato = mes == prazoMeses ? 0m : saldoExato - amortizacaoExata;
                parcelas.Add(MatematicaFinanceira.MontarParcela(mes, saldoExato, proximoSaldoExato, saldoExato * taxaMensal));
                saldoExato = proximoSaldoExato;
            }

            return parcelas;
        }

        public decimal AmortizacaoExataDoMes(decimal saldoAbertura, decimal valorFinanciado, decimal taxaMensal, int prazoMeses, int mes) =>
            valorFinanciado / prazoMeses;
    }
}
