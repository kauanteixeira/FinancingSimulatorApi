namespace SimuladorFinanciamentoApi.Domain.Calculo
{
    /// <summary>Tabela Price: parcela fixa (PMT) com juros compostos.</summary>
    public class PriceCalculator : ISistemaAmortizacao
    {
        public TipoFinanciamento Tipo => TipoFinanciamento.Price;

        public List<Parcela> CalcularParcelas(decimal valorFinanciado, decimal taxaMensal, int prazoMeses)
        {
            var parcelas = new List<Parcela>(prazoMeses);

            // PMT = PV * i / (1 - (1 + i)^-n). Escrito com 1/fator para não estourar o decimal com valores altos.
            var fator = MatematicaFinanceira.Potencia(1m + taxaMensal, prazoMeses);
            var parcelaExata = valorFinanciado * taxaMensal / (1m - 1m / fator);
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
    }
}
