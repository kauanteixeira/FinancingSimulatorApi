using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using SimuladorFinanciamentoApi.DTOs.Requests;
using SimuladorFinanciamentoApi.DTOs.Responses;
using SimuladorFinanciamentoApi.Services;
using Xunit;
using static ApiHelpers;

public class FabricaComFalha : Fabrica
{
    protected override void AjustarServicos(IServiceCollection s) => s.AddScoped<ISimuladorService, SimuladorQueFalha>();

    private class SimuladorQueFalha : ISimuladorService
    {
        private static Exception Falha() => new InvalidOperationException("SEGREDO-INTERNO Host=db;Password=abc");
        public SimuladorFinanciamentoApi.Domain.ParametrosSimulacao Preparar(SimulacaoRequestDto request) => throw Falha();
        public SimulacaoResponseDto Simular(SimuladorFinanciamentoApi.Domain.ParametrosSimulacao parametros) => throw Falha();
        public SimulacaoResponseDto SimularFinanciamento(SimulacaoRequestDto request) => throw Falha();
        public ComparacaoResponseDto Comparar(CompararSimulacaoRequestDto request) => throw Falha();
        public ReversaResponseDto SimularReversa(ReversaRequestDto request) => throw Falha();
        public AmortizacaoExtraResponseDto SimularAmortizacaoExtra(AmortizacaoExtraRequestDto request) => throw Falha();
    }
}

public class FabricaDev : Fabrica { protected override string Ambiente => "Development"; }

public class ErrosEValidacaoTests : IClassFixture<Fabrica>, IClassFixture<FabricaComFalha>, IClassFixture<FabricaDev>
{
    private readonly Fabrica _f; private readonly FabricaComFalha _falha; private readonly FabricaDev _dev;
    public ErrosEValidacaoTests(Fabrica f, FabricaComFalha falha, FabricaDev dev) { _f = f; _falha = falha; _dev = dev; }

    private static object Sim(decimal imovel = 100000, decimal entrada = 0, decimal taxa = 1, int prazo = 12, string tipo = "SAC") =>
        new { valorImovel = imovel, valorEntrada = entrada, taxaJuros = taxa, prazoFinanciamento = prazo, tipoFinanciamento = tipo };

    private Task<HttpResponseMessage> Simular(object corpo) => _f.CreateClient().PostAsJsonAsync("/api/Simulacao", corpo);

    [Fact]
    public async Task Validacao_DevolveEnvelope_ComMensagemLegivel()
    {
        var r = await Simular(Sim(imovel: 0));
        await AssertEnvelopeDeErro(r, 400, "valor do imóvel");
        var j = await r.LerJson();
        Assert.False(j.TryGetProperty("errors", out _));   // nada de ProblemDetails
        Assert.False(j.TryGetProperty("type", out _));
    }

    [Fact]
    public async Task Validacao_JuntaMensagensDeVariosCampos()
    {
        var r = await Simular(Sim(imovel: 0, taxa: 50, prazo: 999));
        var msg = (await r.LerJson()).GetProperty("message").GetString()!;
        Assert.Contains("valor do imóvel", msg); Assert.Contains("taxa de juros", msg); Assert.Contains("prazo", msg);
    }

    [Fact]
    public async Task JsonMalformado_OuTipoErrado_DevolveEnvelope400()
    {
        var c = _f.CreateClient();
        var ruim = await c.PostAsync("/api/Simulacao", new StringContent("{ nao eh json", Encoding.UTF8, "application/json"));
        await AssertEnvelopeDeErro(ruim, 400);
        var tipoErrado = await c.PostAsync("/api/Simulacao", new StringContent("{\"valorImovel\":\"abc\"}", Encoding.UTF8, "application/json"));
        await AssertEnvelopeDeErro(tipoErrado, 400);
        var texto = await tipoErrado.Content.ReadAsStringAsync();
        Assert.True(texto.Length < 300, texto); Assert.DoesNotContain("LineNumber", texto); Assert.DoesNotContain("System.", texto, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RegraDeNegocio_EntradaMaiorQueImovel_E_TipoInvalido()
    {
        await AssertEnvelopeDeErro(await Simular(Sim(imovel: 100000, entrada: 200000)), 400, "entrada");
        await AssertEnvelopeDeErro(await Simular(Sim(imovel: 100000, entrada: 100000)), 400, "entrada");
        await AssertEnvelopeDeErro(await Simular(Sim(tipo: "FOO")), 400, "SAC");
        await AssertEnvelopeDeErro(await Simular(Sim(tipo: "1")), 400, "SAC");
    }

    [Fact]
    public async Task ValorEnorme_NaoDerrubaMais_Retorna400()
    {
        var r = await Simular(Sim(imovel: 79228162514264337593543950335m, taxa: 15, prazo: 420, tipo: "PRICE"));
        await AssertEnvelopeDeErro(r, 400, "valor do imóvel");
    }

    [Theory]
    [InlineData(100_000_000, 0, 1, 420, "PRICE", 200)]      // valor, taxa e prazo no limite maximo
    [InlineData(1, 0, 0.01, 1, "SAC", 200)]                 // limite minimo de tudo
    [InlineData(100000, 99999.99, 15, 12, "price", 200)]    // entrada quase igual ao imovel
    [InlineData(100000, 0, 0.01, 360, "sac", 200)]
    [InlineData(100_000_001, 0, 1, 12, "SAC", 400)]         // acima do limite
    [InlineData(100000, 0, 0.009, 12, "SAC", 400)]          // taxa abaixo do minimo
    [InlineData(100000, 0, 15.01, 12, "SAC", 400)]          // taxa acima do maximo
    [InlineData(100000, 0, 1, 0, "SAC", 400)]               // prazo abaixo
    [InlineData(100000, 0, 1, 421, "SAC", 400)]             // prazo acima
    [InlineData(100000, -1, 1, 12, "SAC", 400)]             // entrada negativa
    public async Task Limites_DeEntrada(decimal imovel, decimal entrada, decimal taxa, int prazo, string tipo, int esperado)
    {
        var r = await Simular(Sim(imovel, entrada, taxa, prazo, tipo));
        Assert.Equal(esperado, (int)r.StatusCode);
        if (esperado == 200)
        {
            var d = (await r.LerJson()).GetProperty("data");
            Assert.Equal(prazo, d.GetProperty("parcelas").GetArrayLength());
        }
        else await AssertEnvelopeDeErro(r, 400);
    }

    [Fact]
    public async Task ErroInesperado_Retorna500Generico_SemVazarDetalhes()
    {
        var r = await _falha.CreateClient().PostAsJsonAsync("/api/Simulacao", Sim());
        await AssertEnvelopeDeErro(r, 500);
        var texto = await r.Content.ReadAsStringAsync();
        Assert.DoesNotContain("SEGREDO", texto); Assert.DoesNotContain("Password", texto); Assert.DoesNotContain("at ", texto);
    }

    [Fact]
    public async Task Cadastro_EmailDuplicado_Retorna409_IgnorandoCaixaEEspacos()
    {
        var email = EmailUnico("dup");
        var c = _f.CreateClient();
        var r1 = await c.PostAsJsonAsync("/api/Usuarios", new { nome = "Dup Um", email, senha = SenhaForte });
        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);
        var r2 = await c.PostAsJsonAsync("/api/Usuarios", new { nome = "Dup Dois", email = $"  {email.ToUpperInvariant()} ", senha = SenhaForte });
        await AssertEnvelopeDeErro(r2, 409, "e-mail");
    }

    [Fact]
    public async Task Email_EhNormalizado_NoCadastro_ELoginAceitaCaixaDiferente()
    {
        var email = EmailUnico("Norm");
        var c = _f.CreateClient();
        var r = await c.PostAsJsonAsync("/api/Usuarios", new { nome = "Norm Teste", email = $" {email.ToUpperInvariant()} ", senha = SenhaForte });
        Assert.Equal(email.ToLowerInvariant(), (await r.LerJson()).GetProperty("data").GetProperty("email").GetString());
        var login = await c.PostAsJsonAsync("/api/Auth/login", new { email = email.ToUpperInvariant(), senha = SenhaForte });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Atualizar_SemEmail_Retorna400_E_EmailDeOutro_Retorna409()
    {
        var a = await _f.Cadastrar("Ana Update");
        var b = await _f.Cadastrar("Beto Update");
        var ca = _f.Com(a.token);
        await AssertEnvelopeDeErro(await ca.PutAsJsonAsync($"/api/Usuarios/{a.id}", new { nome = "Ana Nova" }), 400, "e-mail");
        await AssertEnvelopeDeErro(await ca.PutAsJsonAsync($"/api/Usuarios/{a.id}", new { nome = "Ana Nova", email = b.email }), 409, "e-mail");
        var ok = await ca.PutAsJsonAsync($"/api/Usuarios/{a.id}", new { nome = "Ana Nova", email = a.email });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
    }

    [Fact]
    public async Task NaoEncontrado_DevolveEnvelope404()
    {
        var a = await _f.Cadastrar("Ana 404");
        await AssertEnvelopeDeErro(await _f.Com(await _f.LoginAdmin()).GetAsync("/api/Usuarios/99999999"), 404, "não encontrado");
        await AssertEnvelopeDeErro(await _f.Com(a.token).GetAsync("/api/Simulacao/99999999"), 404, "não encontrada");
    }

    [Fact]
    public async Task Jwt_AusenteInvalidoOuExpirado_Retorna401SemCorpo()
    {
        foreach (var token in new[] { null, "lixo", "aaa.bbb.ccc" })
        {
            var c = _f.CreateClient();
            if (token != null) c.DefaultRequestHeaders.Authorization = new("Bearer", token);
            var r = await c.GetAsync("/api/Auth/me");
            Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
            Assert.Equal("", await r.Content.ReadAsStringAsync());   // o front depende de 401 sem message
        }
    }

    [Fact]
    public async Task Login_CredenciaisErradas_Retorna401ComMessage_SemRevelarSeEmailExiste()
    {
        var u = await _f.Cadastrar("Login Errado");
        var c = _f.CreateClient();
        var senhaErrada = await c.PostAsJsonAsync("/api/Auth/login", new { email = u.email, senha = "outra-senha" });
        var emailInexistente = await c.PostAsJsonAsync("/api/Auth/login", new { email = EmailUnico("naoexiste"), senha = SenhaForte });
        await AssertEnvelopeDeErro(senhaErrada, 401);
        await AssertEnvelopeDeErro(emailInexistente, 401);
        Assert.Equal((await senhaErrada.LerJson()).GetProperty("message").GetString(), (await emailInexistente.LerJson()).GetProperty("message").GetString());
    }

    [Fact]
    public async Task Swagger_SoExisteEmDevelopment()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _f.CreateClient().GetAsync("/swagger/v1/swagger.json")).StatusCode);
        var dev = await _dev.CreateClient().GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, dev.StatusCode);
        var texto = await dev.Content.ReadAsStringAsync();
        Assert.Contains("\"bearer\"", texto);          // botão Authorize
        Assert.Contains("/api/Simulacao/salvar", texto);
    }

    [Fact]
    public async Task Me_DevolveMesmosNomesDeCampoDeAntes()
    {
        var u = await _f.Cadastrar("Me Teste");
        var d = (await (await _f.Com(u.token).GetAsync("/api/Auth/me")).LerJson()).GetProperty("data");
        Assert.Equal(u.id.ToString(), d.GetProperty("userId").GetString());
        Assert.Equal("Me Teste", d.GetProperty("userName").GetString());
        Assert.Equal(u.email, d.GetProperty("userEmail").GetString());
    }
}
