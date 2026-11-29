using SimuladorFinanciamentoApi.Domain.Calculo;

namespace SimuladorFinanciamentoApi.Domain.Custos
{
    public interface ICalculadoraCustos
    {
        /// <summary>
        /// Preenche os custos de cada parcela (MIP, DFI, taxa e encargo total) e devolve os totais e o CET.
        /// Não altera saldo devedor, juros nem amortização.
        /// </summary>
        ResultadoCustos Calcular(decimal valorImovel, decimal valorEntrada, decimal valorFinanciado, IReadOnlyList<Parcela> parcelas, CustosAdicionais custos);
    }

    /// <summary>
    /// Parcela real e CET. Por parcela k: MIP = saldo de abertura * MIP%, DFI = valor do imóvel * DFI%, tarifa fixa.
    /// CET = taxa interna de retorno do fluxo: mês 0 entra o valor financiado e sai a avaliação; meses 1 a n saem os encargos.
    /// ITBI e escritura/registro ficam fora do CET (despesas de terceiros). Valores exibidos são arredondados em centavos;
    /// o CET usa os valores exatos, sem arredondar no meio do cálculo. A TIR é a única conta em double (convertida no final).
    /// </summary>
    public sealed class CalculadoraCustos : ICalculadoraCustos
    {
        private const int MaximoIteracoes = 200;
        private const double Tolerancia = 1e-14;      // largura final do intervalo da bisseção (bem abaixo dos 1e-10 pedidos)
        private const double LimiteSuperiorInicial = 1.0;
        private const double LimiteSuperiorMaximo = 1000.0;

        public ResultadoCustos Calcular(decimal valorImovel, decimal valorEntrada, decimal valorFinanciado, IReadOnlyList<Parcela> parcelas, CustosAdicionais c)
        {
            var mip = c.MipPercentualMensal / 100m;
            var dfi = c.DfiPercentualMensal / 100m;
            var tarifa = MatematicaFinanceira.Arredondar(c.TaxaAdministracaoMensal);
            var dfiMensal = MatematicaFinanceira.Arredondar(valorImovel * dfi);

            decimal totalMip = 0, totalDfi = 0, totalTarifa = 0, totalPago = 0;
            var saidasExatas = new double[parcelas.Count];

            for (int i = 0; i < parcelas.Count; i++)
            {
                var p = parcelas[i];
                p.SeguroMip = MatematicaFinanceira.Arredondar(p.SaldoAberturaExato * mip);
                p.SeguroDfi = dfiMensal;
                p.TaxaAdministracao = tarifa;
                p.EncargoTotal = p.Valor + p.SeguroMip + p.SeguroDfi + p.TaxaAdministracao;

                totalMip += p.SeguroMip.Value;
                totalDfi += p.SeguroDfi.Value;
                totalTarifa += tarifa;
                totalPago += p.EncargoTotal.Value;
                saidasExatas[i] = (double)(p.ValorExato + p.SaldoAberturaExato * mip + valorImovel * dfi + c.TaxaAdministracaoMensal);
            }

            var itbi = MatematicaFinanceira.Arredondar(valorImovel * c.ItbiPercentual / 100m);
            var registro = MatematicaFinanceira.Arredondar(valorImovel * c.RegistroPercentual / 100m);
            var avaliacao = MatematicaFinanceira.Arredondar(c.Avaliacao);
            var iniciais = itbi + registro + avaliacao;

            var cet = TaxaInterna((double)(valorFinanciado - c.Avaliacao), saidasExatas);

            return new ResultadoCustos(
                totalMip, totalDfi, totalTarifa, totalPago, itbi, registro, avaliacao, iniciais,
                CustoTotalOperacao: valorEntrada + totalPago + iniciais,
                EntradaRealNecessaria: valorEntrada + iniciais,
                CetMensal: cet is { } r ? (decimal)(r * 100.0) : null,
                CetAnual: cet is { } r2 ? (decimal)((Math.Pow(1.0 + r2, 12) - 1.0) * 100.0) : null,
                ReferenciaDidatica: c.ReferenciaDidatica,
                ParametrosUsados: c);
        }

        /// <summary>
        /// Taxa mensal r (fração) tal que soma(saida_k / (1+r)^k) = entrada líquida. Bisseção: o valor presente decresce com r.
        /// Devolve null se a entrada líquida não for positiva (CET indefinido).
        /// </summary>
        internal static double? TaxaInterna(double entradaLiquida, double[] saidas)
        {
            if (entradaLiquida <= 0) return null;

            double ValorPresente(double r)
            {
                var fator = 1.0 / (1.0 + r);
                double desconto = 1.0, soma = 0.0;
                foreach (var saida in saidas)
                {
                    desconto *= fator;
                    soma += saida * desconto;
                }
                return soma;
            }

            double baixo = 0.0, alto = LimiteSuperiorInicial;
            if (ValorPresente(baixo) < entradaLiquida) return null;   // saídas somam menos que a entrada: sem taxa não negativa
            while (ValorPresente(alto) > entradaLiquida && alto < LimiteSuperiorMaximo) alto *= 2.0;

            for (int i = 0; i < MaximoIteracoes && alto - baixo > Tolerancia; i++)
            {
                var meio = (baixo + alto) / 2.0;
                if (ValorPresente(meio) > entradaLiquida) baixo = meio; else alto = meio;
            }
            return (baixo + alto) / 2.0;
        }
    }
}
