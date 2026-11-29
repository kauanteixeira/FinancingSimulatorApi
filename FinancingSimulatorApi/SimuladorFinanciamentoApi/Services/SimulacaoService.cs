using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Configuration;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Exceptions;

namespace SimuladorFinanciamentoApi.Services
{
    public class SimulacaoService : ISimulacaoService
    {
        // Uma trava por usuário dentro do processo; no PostgreSQL há também a trava de linha (FOR UPDATE) na transação.
        private static readonly ConcurrentDictionary<int, SemaphoreSlim> TravasPorUsuario = new();

        private readonly AppDbContext _context;
        private readonly ISimuladorService _simuladorService;
        private readonly LimitesSimulacaoConfig _limites;

        public SimulacaoService(AppDbContext context, ISimuladorService simuladorService, LimitesSimulacaoConfig limites)
        {
            _context = context;
            _simuladorService = simuladorService;
            _limites = limites;
        }

        public async Task<SimulacaoResponseDto> SimularESalvarAsync(SimulacaoRequestDto request, int usuarioId)
        {
            // Valida, resolve os custos e calcula antes de gravar. O que fica guardado são os parâmetros efetivos.
            var parametros = _simuladorService.Preparar(request);
            var resposta = _simuladorService.Simular(parametros);

            var travaLocal = TravasPorUsuario.GetOrAdd(usuarioId, _ => new SemaphoreSlim(1, 1));
            await travaLocal.WaitAsync();
            try
            {
                // No PostgreSQL: transação com a linha do usuário bloqueada. Uma segunda requisição do mesmo usuário espera
                // aqui e, ao continuar, relê a contagem já com a simulação da primeira (READ COMMITTED).
                await using var transacao = _context.Database.IsRelational() ? await _context.Database.BeginTransactionAsync() : null;
                if (transacao != null)
                {
                    await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT \"Id\" FROM \"Usuarios\" WHERE \"Id\" = {usuarioId} FOR UPDATE");
                }

                if (!await _context.Usuarios.AnyAsync(u => u.Id == usuarioId))
                    throw new RecursoNaoEncontradoException("Usuário não encontrado.");

                var salvas = await _context.Simulacoes.CountAsync(s => s.UsuarioId == usuarioId);
                if (salvas >= _limites.MaximoSimulacoesSalvasPorUsuario)
                    throw new ConflitoException($"Você atingiu o limite de {_limites.MaximoSimulacoesSalvasPorUsuario} simulações salvas. Exclua uma para salvar outra.");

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

                if (transacao != null) await transacao.CommitAsync();
            }
            finally
            {
                travaLocal.Release();
            }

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
            return _simuladorService.Simular(ParametrosDe(simulacao));
        }

        public async Task ExcluirAsync(UsuarioAutenticado solicitante, int simulacaoId)
        {
            var simulacao = await _context.Simulacoes.FirstOrDefaultAsync(s => s.Id == simulacaoId)
                ?? throw new RecursoNaoEncontradoException("Simulação não encontrada.");

            if (!solicitante.EhAdmin && simulacao.UsuarioId != solicitante.Id)
                throw new AcessoNegadoException();

            _context.Simulacoes.Remove(simulacao);
            await _context.SaveChangesAsync();
        }

        public async Task<ComparacaoSalvasResponseDto> CompararSalvasAsync(int usuarioId, CompararSalvasRequestDto request)
        {
            var ids = request.Ids ?? new List<int>();
            if (ids.Count < _limites.MinimoSimulacoesNaComparacao || ids.Count > _limites.MaximoSimulacoesNaComparacao)
                throw new RegraDeNegocioException($"Selecione de {_limites.MinimoSimulacoesNaComparacao} a {_limites.MaximoSimulacoesNaComparacao} simulações para comparar.");
            if (ids.Distinct().Count() != ids.Count)
                throw new RegraDeNegocioException("Não repita a mesma simulação na comparação.");

            var simulacoes = await _context.Simulacoes.AsNoTracking().Where(s => ids.Contains(s.Id)).ToListAsync();
            if (simulacoes.Count != ids.Count)
                throw new RecursoNaoEncontradoException("Alguma das simulações selecionadas não foi encontrada.");
            if (simulacoes.Any(s => s.UsuarioId != usuarioId))
                throw new AcessoNegadoException("Você só pode comparar as suas próprias simulações.");

            var itens = ids.Select(id =>
            {
                var s = simulacoes.Single(x => x.Id == id);
                var p = ParametrosDe(s);
                var r = _simuladorService.Simular(p);
                return new ItemComparacaoSalvaDto
                {
                    Id = s.Id,
                    DataCriacao = s.DataCriacao,
                    Sistema = p.Sistema,
                    ValorImovel = p.ValorImovel,
                    ValorEntrada = p.ValorEntrada,
                    TaxaJuros = p.TaxaJuros,
                    PrazoMeses = p.PrazoMeses,
                    PrimeiraParcela = r.Parcelas[0].Valor,
                    TotalPago = r.TotalPago,
                    TotalJuros = r.TotalJuros,
                    CetAnual = r.Custos?.CetAnual
                };
            }).ToList();

            var menorTotal = itens.Min(i => i.TotalPago);
            var menorParcela = itens.Min(i => i.PrimeiraParcela);
            foreach (var i in itens)
            {
                i.MenorTotalPago = i.TotalPago == menorTotal;
                i.MenorPrimeiraParcela = i.PrimeiraParcela == menorParcela;
            }

            return new ComparacaoSalvasResponseDto { Simulacoes = itens };
        }

        // Simulações novas usam os parâmetros guardados (inclusive custos); as antigas, as colunas.
        private static ParametrosSimulacao ParametrosDe(Simulacao s) =>
            ParametrosSimulacao.Desserializar(s.ParametrosJson)
                ?? new ParametrosSimulacao(s.ValorImovel, s.ValorEntrada, s.TaxaJuros, s.PrazoMeses, s.SistemaAmortizacao);
    }
}
