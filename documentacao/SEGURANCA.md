# Segurança da API

Revisão pelo OWASP API Security Top 10 (2023). Cada linha tem o achado, a correção e o teste que a prova. Os testes ficam em `FinancingSimulatorApi/SimuladorFinanciamentoApi.Tests/`.

## Achados e correções

| OWASP | Achado | Correção | Teste |
|-------|--------|----------|-------|
| API1 BOLA | Qualquer usuário lia, editava e apagava contas por Id; simulação por Id | Checagem de dono no controller e **no serviço** (`UsuarioAutenticado`); simulação alheia dá 404, conta alheia dá 403 | `PermissoesTests` (`ObterUsuario_...`, `AtualizarUsuario_...`, `DetalheDeSimulacao_...`) |
| API2 Autenticação quebrada | Sem limite de tentativas de login; senha mínima 6; e-mail duplicado; tempo de resposta revelava e-mail existente; chave JWT sem tamanho mínimo | Rate limit de login (5/min por IP); senha forte; índice único e checagem de e-mail; hash falso no login; `Jwt:Key` com 32 bytes ou mais e `ClockSkew` de 30 s, falhando na inicialização | `SegurancaTests.RateLimit_Login...`, `PoliticaDeSenha`, `Cadastro_EmailDuplicado...`, `Jwt_ChaveCurta_FalhaNaInicializacao` |
| API3 BOPLA | Risco de mass assignment (`role`, `id` no corpo) | DTOs de entrada não têm `Role` nem `Id`; respostas nunca trazem hash de senha | `Cadastro_Anonimo_..._MesmoComRoleNoCorpo`, `Usuario_NaoAlteraOProprioRole`, `ListarUsuarios_...` |
| API4 Consumo irrestrito | Valor enorme gerava 500; sem limite de corpo nem de requisições | Faixas de entrada (valor 1 a 100.000.000, prazo 1 a 420, taxa 0,01 a 15); corpo máximo de 32 KB (413); rate limit geral 100/min e simulação 30/min por IP | `Limites_DeEntrada`, `CorpoGrande_Retorna413NoEnvelope`, `RateLimit_Simulacao...`, `RateLimit_Geral...` |
| API5 BFLA | Rotas administrativas abertas a qualquer autenticado | Perfis, policy `SomenteAdmin`, 403 no envelope, último Admin protegido | `PermissoesTests` (linhas da matriz) |
| API6 Fluxos sensíveis | Cadastro e login sem freio | Cadastro e login sob o limite geral de 100/min e o de login (5/min) por IP | `SegurancaTests` |
| API7 SSRF | Não se aplica (a API não faz requisições a URLs informadas pelo usuário) | n/a | n/a |
| API8 Configuração insegura | Swagger em produção; CORS fixo no código; sem HTTPS/HSTS; sem cabeçalhos; cabeçalho `Server`; vazamento de `ex.Message` | Swagger só em Development; `Cors:Origins` por configuração (localhost só em Development); HTTPS e HSTS fora de Development; `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`; `Server` removido; middleware de exceções sem stack trace | `Swagger_SoExisteEmDevelopment`, `Cors_*`, `Cabecalhos_DeSeguranca_ESemServer`, `Https_*`, `ErroInesperado_Retorna500Generico_SemVazarDetalhes` |
| API9 Inventário | Documentação exposta fora de desenvolvimento | Swagger desligado fora de Development; contrato em `CONTRATO_API.md` | `Swagger_SoExisteEmDevelopment` |
| API10 Consumo inseguro de APIs | Não se aplica (nenhuma API externa consumida) | n/a | n/a |
| Dependências | `Microsoft.OpenApi` 2.4.1 vulnerável (NU1903) | Fixado em 2.13.1 (Fase 8) | `dotnet list package --vulnerable --include-transitive` |
| Segredos | `appsettings.json` já fora do git | `appsettings.Example.json` com todas as chaves e **sem valores**; Admin e JWT por User Secrets ou variável de ambiente | revisão do diff (Fase 10) |
| Pré-sequestro do Admin | Promover conta existente ao criar o Admin inicial permitiria a quem cadastrasse o e-mail antes virar Admin | Admin só é criado com e-mail novo; conta existente nunca é promovida | `AdminInicialTests.ContaExistenteComOEmailDoAdmin_NaoEhPromovida` |

## Riscos aceitos

1. **Perfil no token (até 2 horas).** Rebaixar ou remover um Admin não invalida o token dele até expirar. Aceito para o TCC. Mitigação futura: tokens mais curtos com refresh, ou checar o perfil no banco nas rotas de Admin.
2. **Sem revogação de token e sem refresh token.** Logout só apaga o token no navegador.
3. **Rate limit por IP em memória.** Vale por instância da API (não distribuído) e, atrás de proxy, depende de `ForwardedHeaders` para enxergar o IP real. Em produção atrás de proxy, configurar `UseForwardedHeaders` com redes confiáveis; sem isso todos os clientes parecem o mesmo IP.
4. **E-mail duplicado revela que o e-mail existe** (resposta 409 no cadastro). Inerente a cadastro sem confirmação por e-mail. O login não revela.
5. **Token no `localStorage` do frontend** (fora do escopo desta etapa; exposto a XSS). Ajustar na etapa do frontend (cookie `HttpOnly` ou CSP rígida).
6. **Sem confirmação de e-mail e sem recuperação de senha.** Fora do escopo.
7. **`AllowedHosts: "*"`** no exemplo. Restringir ao domínio real em produção.
8. **Listagens sem paginação** (`GET /api/Usuarios`, `GET /api/Simulacao/todas`, histórico). Aceitável no volume do TCC; paginar na etapa 2 se crescer. O corpo é limitado e a rota exige Admin (exceto o histórico, que só devolve as próprias simulações).
9. **Cabeçalho `Content-Security-Policy` não adicionado**: a API devolve só JSON; a CSP faz sentido no frontend.
10. **Senhas antigas fracas continuam válidas.** Contas criadas antes da política forte mantêm a senha (o login não exige tamanho mínimo). Não há troca de senha na API; fica para a etapa 2.

## Como configurar com segurança

Ver o README (User Secrets, variáveis de ambiente, `Admin:Email` e `Admin:Senha`). Nunca commitar `appsettings.json`, `appsettings.Development.json` nem segredos.
