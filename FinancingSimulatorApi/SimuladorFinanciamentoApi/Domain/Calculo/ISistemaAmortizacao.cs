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
    }
}
