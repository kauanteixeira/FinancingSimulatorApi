using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Exceptions;

namespace SimuladorFinanciamentoApi.Services
{
    public class SimulacaoService : ISimulacaoService
    {
        private readonly AppDbContext _context;
        private readonly ISimuladorService _simuladorService;

        public SimulacaoService(AppDbContext context, ISimuladorService simuladorService)
        {
            _context = context;
            _simuladorService = simuladorService;
        }

        public async Task<SimulacaoResponseDto> SimularESalvarAsync(SimulacaoRequestDto request, int usuarioId)
        {
            // Valida, resolve os custos e calcula antes de gravar. O que fica guardado são os parâmetros efetivos.
            var parametros = _simuladorService.Preparar(request);
            var resposta = _simuladorService.Simular(parametros);

            _context.Simulacoes.Add(new Simulacao
            {
                ValorImovel = request.ValorImovel,
                ValorEntrada = request.ValorEntrada,
                TaxaJuros = request.TaxaJuros,
                PrazoMeses = request.PrazoFinanciamento,
                SistemaAmortizacao = parametros.Sistema,
                ParametrosJson = parametros.Serializar(),
                VersaoCalculo = VersoesCalculo.Atual,
                UsuarioId = usuarioId,
                DataCriacao = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            return resposta;
        }

        public async Task<List<SimulacaoHistoricoResponseDto>> ObterHistoricoAsync(int usuarioId)
        {
            return await _context.Simulacoes
                .AsNoTracking()
                .Where(s => s.UsuarioId == usuarioId)
                .OrderByDescending(s => s.DataCriacao)
                .Select(s => new SimulacaoHistoricoResponseDto
                {
                    Id = s.Id,
                    ValorImovel = s.ValorImovel,
                    ValorEntrada = s.ValorEntrada,
                    PrazoMeses = s.PrazoMeses,
                    TaxaJuros = s.TaxaJuros,
                    SistemaAmortizacao = s.SistemaAmortizacao,
                    DataCriacao = s.DataCriacao
                })
                .ToListAsync();
        }

        public async Task<List<SimulacaoAdminResponseDto>> ListarTodasAsync(UsuarioAutenticado solicitante)
        {
            if (!solicitante.EhAdmin)
                throw new AcessoNegadoException();

            return await _context.Simulacoes
                .AsNoTracking()
                .OrderByDescending(s => s.DataCriacao)
                .Select(s => new SimulacaoAdminResponseDto
                {
                    Id = s.Id,
                    UsuarioId = s.UsuarioId,
                    ValorImovel = s.ValorImovel,
                    ValorEntrada = s.ValorEntrada,
                    PrazoMeses = s.PrazoMeses,
                    TaxaJuros = s.TaxaJuros,
                    SistemaAmortizacao = s.SistemaAmortizacao,
                    DataCriacao = s.DataCriacao
                })
                .ToListAsync();
        }

        public async Task<SimulacaoResponseDto> ObterDetalhesAsync(UsuarioAutenticado solicitante, int simulacaoId)
        {
            var simulacao = await _context.Simulacoes
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == simulacaoId && (solicitante.EhAdmin || s.UsuarioId == solicitante.Id))
                ?? throw new RecursoNaoEncontradoException("Simulação não encontrada.");

            // Simulações novas reproduzem o resultado a partir dos parâmetros guardados (inclusive os custos);
            // as antigas, sem JSON, usam as colunas.
            var parametros = ParametrosSimulacao.Desserializar(simulacao.ParametrosJson)
                ?? new ParametrosSimulacao(simulacao.ValorImovel, simulacao.ValorEntrada, simulacao.TaxaJuros, simulacao.PrazoMeses, simulacao.SistemaAmortizacao);

            return _simuladorService.Simular(parametros);
        }
    }
}
