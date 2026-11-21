using System.Globalization;
using SimuladorFinanciamentoApi.Domain.Calculo;

namespace SimuladorFinanciamentoApi.Domain.Perfil
{
    /// <summary>
    /// Análise de capacidade de pagamento por regras simples e explicáveis (sem machine learning).
    /// Classe pura: sem EF e sem HTTP. Todos os parâmetros vêm de <see cref="ConfiguracaoPerfilFinanceiro"/>.
    /// </summary>
    public sealed class AvaliadorPerfil : IAvaliadorPerfil
    {
        public const string Aviso = "Análise educacional baseada em regras simples. Não é aprovação de crédito e não substitui a análise de um banco.";
        private const int LimiteDeAjustesDeCentavos = 1000;

        private readonly ConfiguracaoPerfilFinanceiro _cfg;
        private readonly ISistemaAmortizacao _sac;
        private readonly ISistemaAmortizacao _price;

        public AvaliadorPerfil(ConfiguracaoPerfilFinanceiro cfg, IEnumerable<ISistemaAmortizacao> sistemas)
        {
            cfg.Validar();
            _cfg = cfg;
            var lista = sistemas.ToList();
            _sac = lista.Single(s => s.Tipo == TipoFinanciamento.Sac);
            _price = lista.Single(s => s.Tipo == TipoFinanciamento.Price);
        }

        public AnalisePerfil Avaliar(DadosPerfil d)
        {
            var rendaBrutaTotal = d.RendaBruta + d.RendaAdicional;
            var rendaLiquidaTotal = d.RendaLiquida + d.RendaAdicional;
            var rendaLivre = rendaLiquidaTotal - d.DespesasFixas - d.ParcelasDividas;

            var limiteBanco = MatematicaFinanceira.TruncarCentavos(Math.Max(0m, _cfg.PercentualRendaLimiteBanco * rendaBrutaTotal - d.ParcelasDividas));
            var limiteSaudavel = MatematicaFinanceira.TruncarCentavos(Math.Max(0m, _cfg.PercentualRendaLivreLimiteSaudavel * rendaLivre));
            var parcelaMaxima = Math.Min(limiteBanco, limiteSaudavel);

            var gastosFixos = d.DespesasFixas + d.ParcelasDividas;
            var comprometimento = rendaLiquidaTotal > 0 ? gastosFixos / rendaLiquidaTotal : 1m;
            var endividamento = rendaBrutaTotal > 0 ? d.ParcelasDividas / rendaBrutaTotal : 1m;
            var mesesReserva = gastosFixos > 0 ? d.ReservaFinanceira / gastosFixos : (d.ReservaFinanceira > 0 ? _cfg.ReservaIdealMeses : 0m);

            var notaComprometimento = Descendente(comprometimento, _cfg.ComprometimentoIdeal, _cfg.ComprometimentoLimite);
            var notaEndividamento = Descendente(endividamento, _cfg.EndividamentoIdeal, _cfg.EndividamentoLimite);
            var notaServico = Math.Min(1m, (decimal)d.TempoServicoMeses / _cfg.TempoServicoIdealMeses);
            var notaRegistro = Math.Min(1m, (decimal)d.TempoRegistroMeses / _cfg.TempoRegistroIdealMeses);
            var notaEstabilidade = (notaServico + notaRegistro) / 2m;
            var notaReserva = Math.Min(1m, mesesReserva / _cfg.ReservaIdealMeses);

            var componentes = new List<ComponenteScore>
            {
                Componente("comprometimento", "Comprometimento da renda", _cfg.PesoComprometimento, notaComprometimento,
                    $"Despesas e dívidas consomem {Pct(comprometimento)} da renda líquida (ideal: até {Pct(_cfg.ComprometimentoIdeal)})."),
                Componente("endividamento", "Endividamento", _cfg.PesoEndividamento, notaEndividamento,
                    $"Parcelas de dívidas somam {Pct(endividamento)} da renda bruta (ideal: até {Pct(_cfg.EndividamentoIdeal)})."),
                Componente("estabilidade", "Estabilidade profissional", _cfg.PesoEstabilidade, notaEstabilidade,
                    $"{d.TempoServicoMeses} meses no emprego atual (ideal: {_cfg.TempoServicoIdealMeses} ou mais) e {d.TempoRegistroMeses} meses de registro (ideal: {_cfg.TempoRegistroIdealMeses} ou mais)."),
                Componente("reserva", "Reserva financeira", _cfg.PesoReserva, notaReserva,
                    $"Sua reserva cobre {Num(mesesReserva)} meses de despesas e dívidas (ideal: {Num(_cfg.ReservaIdealMeses)} ou mais).")
            };

            var scoreExato = _cfg.PesoComprometimento * notaComprometimento + _cfg.PesoEndividamento * notaEndividamento
                           + _cfg.PesoEstabilidade * notaEstabilidade + _cfg.PesoReserva * notaReserva;
            var score = (int)Math.Round(scoreExato, MidpointRounding.AwayFromZero);

            // Renda livre negativa é vermelho por regra, mesmo que as outras notas sejam boas.
            var semaforo = rendaLivre < 0 ? Semaforos.Vermelho
                : score >= _cfg.ScoreMinimoVerde ? Semaforos.Verde
                : score >= _cfg.ScoreMinimoAmarelo ? Semaforos.Amarelo
                : Semaforos.Vermelho;

            var fortes = new List<string>();
            var atencao = new List<string>();
            Explicar(d, rendaLivre, comprometimento, endividamento, mesesReserva, parcelaMaxima, fortes, atencao);

            Recomendacao? recomendacao = null;
            PlanoAjuste? plano = null;
            if (d.Objetivo is { } objetivo)
            {
                (recomendacao, plano) = AvaliarObjetivo(objetivo, parcelaMaxima, d.ReservaFinanceira);
            }

            return new AnalisePerfil(rendaBrutaTotal, rendaLiquidaTotal, rendaLivre, limiteBanco, limiteSaudavel, parcelaMaxima,
                score, semaforo, componentes, fortes, atencao, Aviso, recomendacao, plano);
        }

        // ---- Objetivo: recomendação e plano de ajuste

        private (Recomendacao, PlanoAjuste?) AvaliarObjetivo(ObjetivoFinanciamento o, decimal parcelaMaxima, decimal reserva)
        {
            var taxaMensal = o.TaxaJuros / 100m;
            var financiado = o.ValorImovel - o.ValorEntrada;
            var sac = _sac.CalcularParcelas(financiado, taxaMensal, o.PrazoMeses);
            var price = _price.CalcularParcelas(financiado, taxaMensal, o.PrazoMeses);

            var parcelaSac = sac[0].Valor;
            var parcelaPrice = price[0].Valor;
            var jurosSac = sac.Sum(p => p.Juros);
            var jurosPrice = price.Sum(p => p.Juros);
            var cabeSac = parcelaSac <= parcelaMaxima;
            var cabePrice = parcelaPrice <= parcelaMaxima;

            string sistema, justificativa;
            if (cabeSac)
            {
                sistema = "SAC";
                justificativa = $"A primeira parcela do SAC ({Moeda(parcelaSac)}) cabe na parcela máxima recomendada ({Moeda(parcelaMaxima)}). O SAC também tem o menor total de juros: {Moeda(jurosSac)} contra {Moeda(jurosPrice)} no Price.";
            }
            else if (cabePrice)
            {
                sistema = "Price";
                justificativa = $"A primeira parcela do SAC ({Moeda(parcelaSac)}) passa da parcela máxima recomendada ({Moeda(parcelaMaxima)}), mas a do Price ({Moeda(parcelaPrice)}) cabe. O Price começa com parcela menor, porém paga mais juros no total: {Moeda(jurosPrice)} contra {Moeda(jurosSac)} no SAC.";
            }
            else
            {
                sistema = "Nenhum";
                justificativa = $"Nem a primeira parcela do SAC ({Moeda(parcelaSac)}) nem a do Price ({Moeda(parcelaPrice)}) cabem na parcela máxima recomendada ({Moeda(parcelaMaxima)}).";
            }

            var recomendacao = new Recomendacao(sistema, justificativa, parcelaSac, parcelaPrice, jurosSac, jurosPrice, cabeSac, cabePrice);
            return (recomendacao, sistema == "Nenhum" ? MontarPlanoAjuste(o, parcelaMaxima, reserva) : null);
        }

        private PlanoAjuste MontarPlanoAjuste(ObjetivoFinanciamento o, decimal parcelaMaxima, decimal reserva)
        {
            var taxaMensal = o.TaxaJuros / 100m;
            var financiado = o.ValorImovel - o.ValorEntrada;

            // 1) Entrada adicional: financiável máximo pela fórmula reversa, depois conferido recalculando o cronograma.
            var financiavelMaximo = MatematicaFinanceira.TruncarCentavos(SimuladorReverso.FinanciavelPrice(parcelaMaxima, taxaMensal, o.PrazoMeses));
            var entradaAdicional = MatematicaFinanceira.CentavoParaCima(Math.Max(0m, financiado - financiavelMaximo));
            for (int i = 0; i < LimiteDeAjustesDeCentavos && entradaAdicional < financiado
                 && PrimeiraParcelaPrice(financiado - entradaAdicional, taxaMensal, o.PrazoMeses) > parcelaMaxima; i++)
            {
                entradaAdicional += 0.01m;
            }
            entradaAdicional = Math.Min(entradaAdicional, financiado);

            // 2) Prazo que faria caber, sem mudar entrada nem imóvel.
            int? prazoQueCabe = null;
            for (int n = o.PrazoMeses + 1; n <= _cfg.PrazoMaximoPlanoAjusteMeses; n++)
            {
                if (PrimeiraParcelaPrice(financiado, taxaMensal, n) <= parcelaMaxima)
                {
                    prazoQueCabe = n;
                    break;
                }
            }

            // 3) Valor máximo do imóvel com a mesma entrada e o mesmo prazo.
            var financiavel = financiavelMaximo;
            for (int i = 0; i < LimiteDeAjustesDeCentavos && financiavel > 0 && PrimeiraParcelaPrice(financiavel, taxaMensal, o.PrazoMeses) > parcelaMaxima; i++)
            {
                financiavel -= 0.01m;
            }
            var valorMaximoImovel = Math.Min(Math.Max(0m, financiavel) + o.ValorEntrada, SimuladorReverso.ValorImovelTeto);

            var reservaCobre = reserva >= entradaAdicional;
            var resumo = $"Para caber, no Price: aumentar a entrada em {Moeda(entradaAdicional)}"
                + (prazoQueCabe is { } n2 ? $", ou alongar o prazo para {n2} meses" : ", ou alongar o prazo (nem 420 meses bastam)")
                + $", ou buscar um imóvel de até {Moeda(valorMaximoImovel)} com a mesma entrada. "
                + (reservaCobre ? "Sua reserva informada cobre a entrada adicional." : "Sua reserva informada não cobre a entrada adicional.");

            return new PlanoAjuste("Price", entradaAdicional, prazoQueCabe, valorMaximoImovel, reservaCobre, resumo);
        }

        private decimal PrimeiraParcelaPrice(decimal financiado, decimal taxaMensal, int prazo) =>
            _price.CalcularParcelas(financiado, taxaMensal, prazo)[0].Valor;

        // ---- Pontos fortes e de atenção

        private void Explicar(DadosPerfil d, decimal rendaLivre, decimal comprometimento, decimal endividamento, decimal mesesReserva,
            decimal parcelaMaxima, List<string> fortes, List<string> atencao)
        {
            if (rendaLivre < 0)
                atencao.Add($"Suas despesas e dívidas superam sua renda líquida em {Moeda(-rendaLivre)} por mês.");

            if (comprometimento <= _cfg.ComprometimentoIdeal)
                fortes.Add($"Despesas e dívidas consomem {Pct(comprometimento)} da sua renda líquida, dentro do ideal (até {Pct(_cfg.ComprometimentoIdeal)}).");
            else
                atencao.Add($"Despesas e dívidas consomem {Pct(comprometimento)} da sua renda líquida, acima do ideal (até {Pct(_cfg.ComprometimentoIdeal)}).");

            if (endividamento <= _cfg.EndividamentoIdeal)
                fortes.Add($"Suas parcelas de dívidas são {Pct(endividamento)} da renda bruta, dentro do ideal (até {Pct(_cfg.EndividamentoIdeal)}).");
            else
                atencao.Add($"Suas parcelas de dívidas são {Pct(endividamento)} da renda bruta, acima do ideal (até {Pct(_cfg.EndividamentoIdeal)}) e reduzem o limite de parcela.");

            if (d.TempoServicoMeses >= _cfg.TempoServicoIdealMeses)
                fortes.Add($"Você tem {d.TempoServicoMeses} meses no emprego atual (ideal: {_cfg.TempoServicoIdealMeses} ou mais).");
            else
                atencao.Add($"Você tem {d.TempoServicoMeses} meses no emprego atual; bancos costumam preferir {_cfg.TempoServicoIdealMeses} meses ou mais.");

            if (d.TempoRegistroMeses >= _cfg.TempoRegistroIdealMeses)
                fortes.Add($"Você tem {d.TempoRegistroMeses} meses de carteira assinada (ideal: {_cfg.TempoRegistroIdealMeses} ou mais).");
            else
                atencao.Add($"Você tem {d.TempoRegistroMeses} meses de carteira assinada; o ideal é {_cfg.TempoRegistroIdealMeses} meses ou mais.");

            if (mesesReserva >= _cfg.ReservaIdealMeses)
                fortes.Add($"Sua reserva cobre {Num(mesesReserva)} meses de despesas e dívidas (ideal: {Num(_cfg.ReservaIdealMeses)} ou mais).");
            else
                atencao.Add($"Sua reserva cobre {Num(mesesReserva)} meses de despesas e dívidas; o ideal é {Num(_cfg.ReservaIdealMeses)} meses ou mais.");

            if (parcelaMaxima > 0)
                fortes.Add($"Sua parcela máxima recomendada é {Moeda(parcelaMaxima)} por mês.");
            else
                atencao.Add("Com a renda e os gastos informados, não há folga para uma parcela de financiamento.");
        }

        // ---- Utilidades

        /// <summary>Pontuação de 0 a 1: máxima até o ideal, zero a partir do limite, linear entre os dois.</summary>
        private static decimal Descendente(decimal valor, decimal ideal, decimal limite) =>
            valor <= ideal ? 1m : valor >= limite ? 0m : (limite - valor) / (limite - ideal);

        private static ComponenteScore Componente(string chave, string nome, decimal peso, decimal nota01, string descricao) =>
            new(chave, nome, peso, Math.Round(peso * nota01, 1, MidpointRounding.AwayFromZero), descricao);

        // Formatação em português sem depender da cultura instalada no servidor.
        private static string Moeda(decimal v) => "R$ " + Troca(v.ToString("N2", CultureInfo.InvariantCulture));
        private static string Pct(decimal fracao) => Troca(Math.Round(fracao * 100m, 1, MidpointRounding.AwayFromZero).ToString("0.#", CultureInfo.InvariantCulture)) + "%";
        private static string Num(decimal v) => Troca(Math.Round(v, 1, MidpointRounding.AwayFromZero).ToString("0.#", CultureInfo.InvariantCulture));
        private static string Troca(string s) => s.Replace(',', '\u0001').Replace('.', ',').Replace('\u0001', '.');
    }
}
