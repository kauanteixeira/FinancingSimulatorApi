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

# Atualização da etapa 2

## Camadas de proteção (resumo)

| Camada | O que faz |
|---|---|
| Senha | Hash BCrypt; política de 8 a 72 bytes com maiúscula, minúscula, número e caractere especial; login com hash falso quando o e-mail não existe (tempo de resposta parecido) |
| Sessão (JWT) | Token de 2 horas, chave de pelo menos 32 bytes (falha na inicialização), issuer e audience validados, `ClockSkew` de 30 segundos; 401 do JWT sem corpo |
| Perfis | Admin e Usuario; policy `SomenteAdmin` no controller **e** verificação de dono no serviço; Usuario só vê o que é seu |
| Limite de requisições | Por IP: login 5, rotas de cálculo anônimas 30 (compartilhadas) e geral 100 por minuto; resposta 429 no envelope com `Retry-After` |
| Corpo da requisição | Máximo de 32 KB (413) |
| Validação | Servidor valida tudo, com limites de faixa em cada campo (valores, prazos, taxas, custos, aportes, perfil); o front repete as regras só para ajudar o usuário |
| Erros | Middleware global: exceção inesperada vira 500 genérico; stack trace e mensagem interna só no log, com `traceId` |
| Rede e navegador | CORS por configuração, HTTPS e HSTS fora de Development, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, sem cabeçalho `Server`; Swagger só em Development |
| Dados pessoais (LGPD) | O perfil financeiro só é acessível pelo próprio dono (nenhuma rota recebe Id de usuário), é apagado junto com a conta (cascata) e **nunca vai para log** (teste automatizado captura todos os logs, inclusive de erro 500). O usuário pode apagar o perfil a qualquer momento |
| Concorrência | O limite de 5 simulações salvas é aplicado em transação com trava da linha do usuário (PostgreSQL), à prova de requisições simultâneas |
| Exportação | O CSV neutraliza células de texto que começam com `=`, `+`, `-` ou `@` |
| Dependências | API sem pacotes vulneráveis (`Microsoft.OpenApi` fixado em 2.13.1); front com `npm audit` limpo (zod 4) |

## Novos riscos aceitos da etapa 2

1. **Rotas anônimas de cálculo** (comparar, reversa, amortização extra) fazem trabalho de CPU sem login. Mitigado pelo limite de 30 requisições por minuto por IP e pelo limite de tamanho do corpo; atrás de proxy é preciso configurar `ForwardedHeaders` (ver risco 3 acima).
2. **Excluir simulação de outro usuário devolve 403**, e não 404, como pedido; isso revela que o Id existe. Informação sem valor sensível (um número sequencial).
3. **Comparar salvas distingue 403 (de outro usuário) de 404 (inexistente)**, pelo mesmo motivo.
4. **O limite de 5 está duplicado no front** (`LIMITE_SIMULACOES_SALVAS`) só para o contador e o botão "Tentar salvar de novo"; a decisão é sempre da API (409).

## Revisões de segurança da etapa 2

Foram feitas com o skill de revisão de segurança sobre o diff da branch, em três pontos:

- **Bloco 1** (comparação, perfil, custos, reversa e front de marco 1): nenhum achado com confiança 8 ou mais.
- **Bloco 2** (amortização extra, exclusão, limite e comparação de salvas, gráficos e exportação): nenhum achado com confiança 8 ou mais. Examinados: verificação de dono em excluir e comparar, SQL parametrizado na trava de linha, neutralização de fórmulas no CSV, parâmetros de URL só numéricos no front.
- **Final** (diff completo da etapa 2): nenhum achado com confiança 8 ou mais. Verificações extras: nenhum segredo no repositório, nenhuma rota anônima sem limite de requisições, nenhum dado do perfil, senha ou token nos logs (conferido num smoke com 513 linhas de log).

Na etapa 1, uma revisão automática apontou o pré-sequestro do Admin inicial (promover uma conta existente); foi corrigido na hora e tem teste.
