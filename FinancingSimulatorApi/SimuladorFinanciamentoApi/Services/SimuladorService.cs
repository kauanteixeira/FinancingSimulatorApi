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
        private readonly Dictionary<TipoFinanciamento, ISistemaAmortizacao> _sistemas;
        private readonly ICalculadoraCustos _calculadoraCustos;
        private readonly ReferenciasDidaticas _referencias;

        public SimuladorService(IEnumerable<ISistemaAmortizacao> sistemas, ICalculadoraCustos calculadoraCustos, ReferenciasDidaticas referencias)
        {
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
