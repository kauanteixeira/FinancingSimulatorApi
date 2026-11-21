using Microsoft.EntityFrameworkCore;
using SimuladorFinanciamentoApi.Data;
using SimuladorFinanciamentoApi.Domain;
using SimuladorFinanciamentoApi.Domain.Perfil;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Exceptions;

namespace SimuladorFinanciamentoApi.Services
{
    public class PerfilFinanceiroService : IPerfilFinanceiroService
    {
        private const string MensagemSemPerfil = "Você ainda não salvou um perfil financeiro.";

        private readonly AppDbContext _context;
        private readonly IAvaliadorPerfil _avaliador;
        private readonly ILogger<PerfilFinanceiroService> _logger;

        public PerfilFinanceiroService(AppDbContext context, IAvaliadorPerfil avaliador, ILogger<PerfilFinanceiroService> logger)
        {
            _context = context;
            _avaliador = avaliador;
            _logger = logger;
        }

        public AnalisePerfil Analisar(PerfilFinanceiroRequestDto dto) => _avaliador.Avaliar(Validar(dto));

        public async Task<PerfilFinanceiroResponseDto> ObterAsync(int usuarioId)
        {
            var perfil = await _context.PerfisFinanceiros.AsNoTracking().FirstOrDefaultAsync(p => p.UsuarioId == usuarioId)
                ?? throw new RecursoNaoEncontradoException(MensagemSemPerfil);
            return ParaResponse(perfil);
        }

        public async Task<PerfilFinanceiroResponseDto> SalvarAsync(int usuarioId, PerfilFinanceiroRequestDto dto)
        {
            var dados = Validar(dto);
            var perfil = await _context.PerfisFinanceiros.FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);
            var novo = perfil == null;
            perfil ??= new PerfilFinanceiro { UsuarioId = usuarioId };
            Preencher(perfil, dados);
            if (novo) _context.PerfisFinanceiros.Add(perfil);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException) when (novo)
            {
                // Duas requisições criaram o primeiro perfil ao mesmo tempo (índice único em UsuarioId): a segunda vira edição.
                _context.Entry(perfil).State = EntityState.Detached;
                var existente = await _context.PerfisFinanceiros.FirstOrDefaultAsync(p => p.UsuarioId == usuarioId)
                    ?? throw new ConflitoException("Não foi possível salvar o perfil agora. Tente novamente.");
                Preencher(existente, dados);
                await _context.SaveChangesAsync();
                perfil = existente;
            }

            _logger.LogInformation("Perfil financeiro do usuário {UsuarioId} {Acao}", usuarioId, novo ? "criado" : "atualizado");
            return ParaResponse(perfil);
        }

        public async Task ExcluirAsync(int usuarioId)
        {
            var perfil = await _context.PerfisFinanceiros.FirstOrDefaultAsync(p => p.UsuarioId == usuarioId)
                ?? throw new RecursoNaoEncontradoException(MensagemSemPerfil);
            _context.PerfisFinanceiros.Remove(perfil);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Perfil financeiro do usuário {UsuarioId} removido", usuarioId);
        }

        // Os campos obrigatórios já foram validados pelos atributos; aqui ficam as regras entre campos.
        private static DadosPerfil Validar(PerfilFinanceiroRequestDto dto)
        {
            if (dto.RendaBruta! + dto.RendaAdicional <= 0 || dto.RendaLiquida! + dto.RendaAdicional <= 0)
                throw new RegraDeNegocioException("Informe uma renda maior que zero (bruta e líquida, somadas à renda adicional).");

            ObjetivoFinanciamento? objetivo = null;
            if (dto.Objetivo is { } o)
            {
                if (o.ValorEntrada! >= o.ValorImovel!)
                    throw new RegraDeNegocioException("No objetivo, o valor de entrada deve ser menor que o valor do imóvel.");
                objetivo = new ObjetivoFinanciamento(o.ValorImovel!.Value, o.ValorEntrada!.Value, o.TaxaJuros!.Value, o.PrazoMeses!.Value);
            }

            return new DadosPerfil(dto.RendaBruta!.Value, dto.RendaLiquida!.Value, dto.DespesasFixas!.Value, dto.ParcelasDividas!.Value,
                dto.TempoServicoMeses!.Value, dto.TempoRegistroMeses!.Value, dto.RendaAdicional, dto.ReservaFinanceira, objetivo);
        }

        private static void Preencher(PerfilFinanceiro p, DadosPerfil d)
        {
            p.RendaBruta = d.RendaBruta;
            p.RendaLiquida = d.RendaLiquida;
            p.RendaAdicional = d.RendaAdicional;
            p.DespesasFixas = d.DespesasFixas;
            p.ParcelasDividas = d.ParcelasDividas;
            p.TempoServicoMeses = d.TempoServicoMeses;
            p.TempoRegistroMeses = d.TempoRegistroMeses;
            p.ReservaFinanceira = d.ReservaFinanceira;
            p.ObjetivoValorImovel = d.Objetivo?.ValorImovel;
            p.ObjetivoValorEntrada = d.Objetivo?.ValorEntrada;
            p.ObjetivoTaxaJuros = d.Objetivo?.TaxaJuros;
            p.ObjetivoPrazoMeses = d.Objetivo?.PrazoMeses;
            p.DataAtualizacao = DateTime.UtcNow;
        }

        private static PerfilFinanceiroResponseDto ParaResponse(PerfilFinanceiro p) => new()
        {
            RendaBruta = p.RendaBruta,
            RendaLiquida = p.RendaLiquida,
            RendaAdicional = p.RendaAdicional,
            DespesasFixas = p.DespesasFixas,
            ParcelasDividas = p.ParcelasDividas,
            TempoServicoMeses = p.TempoServicoMeses,
            TempoRegistroMeses = p.TempoRegistroMeses,
            ReservaFinanceira = p.ReservaFinanceira,
            Objetivo = p.ObjetivoValorImovel == null ? null : new ObjetivoFinanciamentoResponseDto
            {
                ValorImovel = p.ObjetivoValorImovel.Value,
                ValorEntrada = p.ObjetivoValorEntrada!.Value,
                TaxaJuros = p.ObjetivoTaxaJuros!.Value,
                PrazoMeses = p.ObjetivoPrazoMeses!.Value
            },
            DataAtualizacao = p.DataAtualizacao
        };
    }
}
