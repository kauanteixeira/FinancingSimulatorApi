using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Calculo;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Exceptions;

namespace SimuladorFinanciamentoApi.Services
{
    public class SimuladorService : ISimuladorService
    {
        private readonly Dictionary<TipoFinanciamento, ISistemaAmortizacao> _sistemas;

        public SimuladorService(IEnumerable<ISistemaAmortizacao> sistemas)
        {
            _sistemas = sistemas.ToDictionary(s => s.Tipo);
        }

        public SimulacaoResponseDto SimularFinanciamento(SimulacaoRequestDto request)
        {
            ValidarEntrada(request);

            if (!TipoFinanciamentoExtensions.TryParse(request.TipoFinanciamento, out var tipo))
            {
                throw new RegraDeNegocioException("Tipo de financiamento deve ser 'SAC' ou 'PRICE'.");
            }

            return Calcular(request, tipo);
        }

        public ComparacaoResponseDto Comparar(CompararSimulacaoRequestDto request)
        {
            ValidarEntrada(request);

            var sac = Calcular(request, TipoFinanciamento.Sac);
            var price = Calcular(request, TipoFinanciamento.Price);

            return new ComparacaoResponseDto
            {
                Sac = sac,
                Price = price,
                Resumo = ComparadorSistemas.Comparar(sac.Parcelas, price.Parcelas)
            };
        }

        private static void ValidarEntrada(FinanciamentoRequestDto request)
        {
            if (request.ValorEntrada >= request.ValorImovel)
            {
                throw new RegraDeNegocioException("O valor de entrada deve ser menor que o valor do imóvel.");
            }
        }

        private SimulacaoResponseDto Calcular(FinanciamentoRequestDto request, TipoFinanciamento tipo)
        {
            var financiamento = new Financiamento
            {
                ValorImovel = request.ValorImovel,
                ValorEntrada = request.ValorEntrada,
                TaxaJuros = request.TaxaJuros,
                PrazoFinanciamento = request.PrazoFinanciamento,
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
                Parcelas = parcelas
            };
        }
    }
}
