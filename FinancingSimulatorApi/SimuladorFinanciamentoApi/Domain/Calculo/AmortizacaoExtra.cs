namespace SimuladorFinanciamentoApi.Domain.Calculo
{
    public enum TipoAporte { Mensal, Unica }

    public enum EfeitoAporte { ReduzirPrazo, ReduzirParcela }

    public static class AporteTextos
    {
        /// <summary>Aceita "Mensal" e "Unica"/"Única", sem diferenciar maiúsculas nem acento.</summary>
        public static bool TryParse(string? texto, out TipoAporte tipo)
        {
            var t = texto?.Trim().Replace("ú", "u").Replace("Ú", "U");
            foreach (var v in Enum.GetValues<TipoAporte>())
                if (string.Equals(v.ToString(), t, StringComparison.OrdinalIgnoreCase)) { tipo = v; return true; }
            tipo = default;
            return false;
        }

        public static bool TryParse(string? texto, out EfeitoAporte efeito)
        {
            var t = texto?.Trim();
            foreach (var v in Enum.GetValues<EfeitoAporte>())
                if (string.Equals(v.ToString(), t, StringComparison.OrdinalIgnoreCase)) { efeito = v; return true; }
            efeito = default;
            return false;
        }
    }

    /// <summary>Plano de aportes. Mensal: o mesmo valor todo mês a partir de MesInicial. Unica: um aporte no mês MesInicial.</summary>
    public sealed record PlanoAporte(TipoAporte Tipo, decimal Valor, int MesInicial, EfeitoAporte Efeito);

    /// <summary>
    /// Linha do cronograma com aportes. <c>Valor</c> é a parcela regular (juros + amortização), sem o aporte.
    /// <c>SaldoAposPagamento</c> é o saldo no fim do mês, depois da parcela e do aporte.
    /// </summary>
    public sealed record ParcelaComAporte(
        int Numero, decimal Valor, decimal Juros, decimal Amortizacao, decimal AmortizacaoExtra,
        decimal SaldoDevedor, decimal SaldoAposPagamento);

    public sealed record CronogramaComAportes(
        IReadOnlyList<ParcelaComAporte> Parcelas,
        decimal TotalPago,
        decimal TotalJuros,
        decimal TotalAportes,
        int Prazo,
        decimal? NovaParcelaInicial);

    public interface ICalculadoraAmortizacaoExtra
    {
        CronogramaComAportes Calcular(ISistemaAmortizacao sistema, decimal valorFinanciado, decimal taxaMensal, int prazoMeses, PlanoAporte plano);
    }

    /// <summary>
    /// Amortização extra, compondo com o sistema de amortização. O cálculo corre em valores exatos e só arredonda para exibir
    /// (mesmo critério de <see cref="MatematicaFinanceira.MontarParcela"/>: as amortizações são diferenças de saldos arredondados,
    /// então a soma fecha o valor financiado e o último saldo é exatamente zero).
    /// O aporte do mês k abate o saldo depois de pagar a parcela k.
    /// ReduzirPrazo: a parcela (Price) ou a amortização (SAC) originais são mantidas e o financiamento termina antes.
    /// ReduzirParcela: o prazo é mantido e, a cada mês, a parcela é recalculada para o saldo e os meses restantes
    /// (Price: nova PMT; SAC: saldo dividido pelos meses restantes). Aporte maior que o saldo restante é limitado ao saldo.
    /// </summary>
    public sealed class CalculadoraAmortizacaoExtra : ICalculadoraAmortizacaoExtra
    {
        public CronogramaComAportes Calcular(ISistemaAmortizacao sistema, decimal valorFinanciado, decimal taxaMensal, int prazoMeses, PlanoAporte plano)
        {
            var linhas = new List<ParcelaComAporte>();
            var saldo = valorFinanciado;

            for (int mes = 1; mes <= prazoMeses && saldo > 0; mes++)
            {
                var jurosExatos = saldo * taxaMensal;
                var mesesRestantes = prazoMeses - mes + 1;

                var amortizacao = plano.Efeito == EfeitoAporte.ReduzirPrazo
                    ? sistema.AmortizacaoExataDoMes(saldo, valorFinanciado, taxaMensal, prazoMeses, mes)
                    : sistema.AmortizacaoExataDoMes(saldo, saldo, taxaMensal, mesesRestantes, 1);

                // Último mês do contrato, ou parcela que já quita o saldo: amortiza tudo o que resta.
                if (mesesRestantes == 1 || amortizacao >= saldo) amortizacao = saldo;

                var aposParcela = saldo - amortizacao;
                var aporte = Math.Min(AporteDoMes(plano, mes), aposParcela);
                var fim = aposParcela - aporte;

                var saldoAbertura = MatematicaFinanceira.Arredondar(saldo);
                var saldoAposParcela = MatematicaFinanceira.Arredondar(aposParcela);
                var saldoFim = MatematicaFinanceira.Arredondar(fim);
                var juros = MatematicaFinanceira.Arredondar(jurosExatos);
                var amortizacaoExibida = saldoAbertura - saldoAposParcela;

                linhas.Add(new ParcelaComAporte(mes, juros + amortizacaoExibida, juros, amortizacaoExibida, saldoAposParcela - saldoFim, saldoAbertura, saldoFim));
                saldo = fim;
            }

            var aportes = linhas.Sum(l => l.AmortizacaoExtra);
            return new CronogramaComAportes(
                linhas,
                TotalPago: linhas.Sum(l => l.Valor) + aportes,
                TotalJuros: linhas.Sum(l => l.Juros),
                TotalAportes: aportes,
                Prazo: linhas.Count,
                NovaParcelaInicial: plano.Efeito == EfeitoAporte.ReduzirParcela
                    ? linhas.FirstOrDefault(l => l.Numero == plano.MesInicial + 1)?.Valor
                    : null);
        }

        private static decimal AporteDoMes(PlanoAporte plano, int mes) => plano.Tipo switch
        {
            TipoAporte.Mensal => mes >= plano.MesInicial ? plano.Valor : 0m,
            _ => mes == plano.MesInicial ? plano.Valor : 0m
        };
    }
}
