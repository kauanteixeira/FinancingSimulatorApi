namespace SimuladorFinanciamentoApi.Domain.Calculo
{
    /// <summary>Estratégia de cálculo de um sistema de amortização (SAC, Price...).</summary>
    public interface ISistemaAmortizacao
    {
        TipoFinanciamento Tipo { get; }

        /// <param name="valorFinanciado">Valor do imóvel menos a entrada.</param>
        /// <param name="taxaMensal">Taxa mensal em fração (0,01 = 1% a.m.).</param>
        /// <param name="prazoMeses">Quantidade de parcelas.</param>
        List<Parcela> CalcularParcelas(decimal valorFinanciado, decimal taxaMensal, int prazoMeses);

        /// <summary>
        /// Amortização exata (sem arredondar) do mês <paramref name="mes"/> de um contrato de <paramref name="valorFinanciado"/>
        /// em <paramref name="prazoMeses"/>, estando o saldo de abertura em <paramref name="saldoAbertura"/>.
        /// Usada pela amortização extra: para recalcular a parcela de um saldo menor, trate-o como um novo financiamento
        /// (valorFinanciado = saldoAbertura, prazoMeses = meses restantes, mes = 1).
        /// </summary>
        decimal AmortizacaoExataDoMes(decimal saldoAbertura, decimal valorFinanciado, decimal taxaMensal, int prazoMeses, int mes);
    }
}
