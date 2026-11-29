using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Calculo;
using SimuladorFinanciamentoApi.Domain.Custos;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Exceptions;

namespace SimuladorFinanciamentoApi.Services
{
    public class SimuladorService : ISimuladorService
    {
        private const int AjustesMaximosDeCentavos = 1000;

        private readonly Dictionary<TipoFinanciamento, ISistemaAmortizacao> _sistemas;
        private readonly ICalculadoraCustos _calculadoraCustos;
        private readonly ReferenciasDidaticas _referencias;
        private readonly ICalculadoraAmortizacaoExtra _calculadoraAporte;

        public SimuladorService(IEnumerable<ISistemaAmortizacao> sistemas, ICalculadoraCustos calculadoraCustos, ReferenciasDidaticas referencias,
            ICalculadoraAmortizacaoExtra calculadoraAporte)
        {
            _calculadoraAporte = calculadoraAporte;
            _sistemas = sistemas.ToDictionary(s => s.Tipo);
            _calculadoraCustos = calculadoraCustos;
            _referencias = referencias;
        }

        public ParametrosSimulacao Preparar(SimulacaoRequestDto request)
        {
            ValidarEntrada(request);

            if (!TipoFinanciamentoExtensions.TryParse(request.TipoFinanciamento, out var tipo))
            {
                throw new RegraDeNegocioException("Tipo de financiamento deve ser 'SAC' ou 'PRICE'.");
            }

            return Parametros(request, tipo);
        }

        public SimulacaoResponseDto SimularFinanciamento(SimulacaoRequestDto request) => Simular(Preparar(request));

        public ComparacaoResponseDto Comparar(CompararSimulacaoRequestDto request)
        {
            ValidarEntrada(request);

            var sac = Simular(Parametros(request, TipoFinanciamento.Sac));
            var price = Simular(Parametros(request, TipoFinanciamento.Price));

            return new ComparacaoResponseDto
            {
                Sac = sac,
                Price = price,
                Resumo = ComparadorSistemas.Comparar(sac.Parcelas, price.Parcelas)
            };
        }

        public ReversaResponseDto SimularReversa(ReversaRequestDto request) => new()
        {
            Sac = Reverso(TipoFinanciamento.Sac, request),
            Price = Reverso(TipoFinanciamento.Price, request)
        };

        /// <summary>
        /// Fórmula inversa do domínio (SimuladorReverso) e conferência recalculando o cronograma pelo simulador direto:
        /// se a primeira parcela exibida passar da parcela máxima por arredondamento, reduz o financiável de centavo em centavo.
        /// </summary>
        private ResultadoReversaDto Reverso(TipoFinanciamento tipo, ReversaRequestDto r)
        {
            var parcelaMaxima = r.ParcelaMaxima!.Value;
            var taxa = r.TaxaJuros!.Value;
            var prazo = r.PrazoMeses!.Value;
            var entrada = r.ValorEntrada;

            var calculo = SimuladorReverso.Calcular(tipo, parcelaMaxima, taxa / 100m, prazo, entrada);
            var financiavel = calculo.ValorFinanciavel;

            SimulacaoResponseDto Recalcular(decimal f) =>
                Simular(new ParametrosSimulacao(f + entrada, entrada, taxa, prazo, tipo.ParaTexto()));

            var simulado = Recalcular(financiavel);
            for (int i = 0; i < AjustesMaximosDeCentavos && financiavel > 0 && simulado.Parcelas[0].Valor > parcelaMaxima; i++)
            {
                financiavel -= 0.01m;
                simulado = Recalcular(financiavel);
            }

            return new ResultadoReversaDto
            {
                ValorFinanciavel = financiavel,
                ImovelMaximo = financiavel + entrada,
                PrimeiraParcela = simulado.Parcelas[0].Valor,
                TotalJuros = simulado.TotalJuros,
                LimitadoAoTeto = calculo.LimitadoAoTeto
            };
        }

        public AmortizacaoExtraResponseDto SimularAmortizacaoExtra(AmortizacaoExtraRequestDto request)
        {
            var parametros = Preparar(request) with { Custos = null };   // custos não se aplicam ao cálculo de aportes
            var plano = MontarPlano(request.AmortizacaoExtra!, parametros);

            TipoFinanciamentoExtensions.TryParse(parametros.Sistema, out var tipo);
            var original = Simular(parametros);
            var comAportes = _calculadoraAporte.Calcular(_sistemas[tipo], parametros.ValorImovel - parametros.ValorEntrada,
                parametros.TaxaJuros / 100m, parametros.PrazoMeses, plano);

            return new AmortizacaoExtraResponseDto
            {
                Original = original,
                ComAportes = comAportes,
                JurosEconomizados = original.TotalJuros - comAportes.TotalJuros,
                MesesEconomizados = original.Parcelas.Count - comAportes.Prazo,
                NovoPrazo = comAportes.Prazo,
                TotalPagoOriginal = original.TotalPago,
                TotalPagoComAportes = comAportes.TotalPago,
                NovaParcelaInicial = comAportes.NovaParcelaInicial
            };
        }

        private static PlanoAporte MontarPlano(AporteRequestDto a, ParametrosSimulacao p)
        {
            if (!AporteTextos.TryParse(a.Tipo, out TipoAporte tipo))
                throw new RegraDeNegocioException("O tipo do aporte deve ser 'Mensal' ou 'Unica'.");
            if (!AporteTextos.TryParse(a.Efeito, out EfeitoAporte efeito))
                throw new RegraDeNegocioException("O efeito do aporte deve ser 'ReduzirPrazo' ou 'ReduzirParcela'.");
            if (a.Valor!.Value > p.ValorImovel)
                throw new RegraDeNegocioException("O valor do aporte não pode passar do valor do imóvel.");
            if (a.MesInicial!.Value > p.PrazoMeses)
                throw new RegraDeNegocioException("O mês do aporte deve estar entre 1 e o prazo do financiamento.");

            return new PlanoAporte(tipo, a.Valor.Value, a.MesInicial.Value, efeito);
        }

        public SimulacaoResponseDto Simular(ParametrosSimulacao p)
        {
            if (!TipoFinanciamentoExtensions.TryParse(p.Sistema, out var tipo))
                throw new RegraDeNegocioException("Tipo de financiamento deve ser 'SAC' ou 'PRICE'.");

            var financiamento = new Financiamento
            {
                ValorImovel = p.ValorImovel,
                ValorEntrada = p.ValorEntrada,
                TaxaJuros = p.TaxaJuros,
                PrazoFinanciamento = p.PrazoMeses,
                Tipo = tipo
            };

            var parcelas = _sistemas[tipo].CalcularParcelas(
                financiamento.ValorFinanciado,
                financiamento.TaxaMensal,
                financiamento.PrazoFinanciamento);

            var resumo = Financiamento.CalcularTotais(parcelas);

            return new SimulacaoResponseDto
            {
                TotalPago = resumo.TotalPago,
                TotalJuros = resumo.TotalJuros,
                TotalAmortizado = resumo.TotalAmortizado,
                Custos = p.Custos == null ? null
                    : _calculadoraCustos.Calcular(p.ValorImovel, p.ValorEntrada, financiamento.ValorFinanciado, parcelas, p.Custos),
                Parcelas = parcelas
            };
        }

        private static void ValidarEntrada(FinanciamentoRequestDto request)
        {
            if (request.ValorEntrada >= request.ValorImovel)
            {
                throw new RegraDeNegocioException("O valor de entrada deve ser menor que o valor do imóvel.");
            }
        }

        private ParametrosSimulacao Parametros(FinanciamentoRequestDto r, TipoFinanciamento tipo) =>
            new(r.ValorImovel, r.ValorEntrada, r.TaxaJuros, r.PrazoFinanciamento, tipo.ParaTexto(), ResolverCustos(r.Custos));

        /// <summary>Campo informado vale; ausente usa o padrão se UsarReferenciaDidatica, senão zero. Sem objeto, sem custos.</summary>
        private CustosAdicionais? ResolverCustos(CustosAdicionaisRequestDto? c)
        {
            if (c == null) return null;

            var usouPadrao = false;
            decimal Valor(decimal? informado, decimal padrao)
            {
                if (informado.HasValue) return informado.Value;
                if (!c.UsarReferenciaDidatica) return 0m;
                usouPadrao = true;
                return padrao;
            }

            var mip = Valor(c.MipPercentualMensal, _referencias.MipPercentualMensal);
            var dfi = Valor(c.DfiPercentualMensal, _referencias.DfiPercentualMensal);
            var tarifa = Valor(c.TaxaAdministracaoMensal, _referencias.TaxaAdministracaoMensal);
            var itbi = Valor(c.ItbiPercentual, _referencias.ItbiPercentual);
            var registro = Valor(c.RegistroPercentual, _referencias.RegistroPercentual);
            var avaliacao = Valor(c.Avaliacao, _referencias.Avaliacao);

            return new CustosAdicionais(mip, dfi, tarifa, itbi, registro, avaliacao, usouPadrao);
        }
    }
}
