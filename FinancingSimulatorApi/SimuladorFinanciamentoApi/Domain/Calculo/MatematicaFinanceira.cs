namespace SimuladorFinanciamentoApi.Domain.Calculo
{
    public static class MatematicaFinanceira
    {
        public const int CasasMonetarias = 2;

        /// <summary>Arredonda valor monetário para centavos (0,005 sobe).</summary>
        public static decimal Arredondar(decimal valor) =>
            Math.Round(valor, CasasMonetarias, MidpointRounding.AwayFromZero);

        /// <summary>Descarta frações de centavo (para baixo). Usado em limites: nunca prometer mais do que o cálculo exato permite.</summary>
        public static decimal TruncarCentavos(decimal valor) => Math.Floor(valor * 100m) / 100m;

        /// <summary>Sobe para o próximo centavo inteiro. Usado em valores mínimos necessários.</summary>
        public static decimal CentavoParaCima(decimal valor) => Math.Ceiling(valor * 100m) / 100m;

        /// <summary>
        /// Potência inteira em decimal por multiplicações sucessivas (sem Math.Pow/double).
        /// Com taxa máxima (15% a.m.) e prazo máximo (420) o resultado cabe no decimal.
        /// </summary>
        public static decimal Potencia(decimal baseValor, int expoente)
        {
            decimal resultado = 1m;
            for (int i = 0; i < expoente; i++)
            {
                resultado *= baseValor;
            }
            return resultado;
        }

        /// <summary>Parcela fixa exata da tabela Price: PV * i / (1 - (1 + i)^-n). Escrita com 1/fator para não estourar o decimal.</summary>
        public static decimal ParcelaFixaPrice(decimal valorFinanciado, decimal taxaMensal, int prazoMeses)
        {
            var fator = Potencia(1m + taxaMensal, prazoMeses);
            return valorFinanciado * taxaMensal / (1m - 1m / fator);
        }

        /// <summary>
        /// Monta a parcela exibida a partir do cronograma exato (sem arredondar no meio do caminho).
        /// O saldo exibido é sempre o saldo exato arredondado e a amortização é a diferença entre dois saldos
        /// exibidos: o erro por parcela fica abaixo de R$ 0,01, a soma das amortizações fecha o valor
        /// financiado e o saldo final é exatamente zero (o saldo exato depois da última parcela é zero).
        /// </summary>
        public static Parcela MontarParcela(int numero, decimal saldoExato, decimal proximoSaldoExato, decimal jurosExatos)
        {
            var saldo = Arredondar(saldoExato);
            var juros = Arredondar(jurosExatos);
            var saldoApos = Arredondar(proximoSaldoExato);
            var amortizacao = saldo - saldoApos;

            return new Parcela
            {
                Numero = numero,
                SaldoDevedor = saldo,
                SaldoAposPagamento = saldoApos,
                SaldoAberturaExato = saldoExato,
                ValorExato = jurosExatos + (saldoExato - proximoSaldoExato),
                Juros = juros,
                Amortizacao = amortizacao,
                Valor = amortizacao + juros
            };
        }
    }
}
