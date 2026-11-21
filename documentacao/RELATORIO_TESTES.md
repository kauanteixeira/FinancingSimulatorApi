# Relatório de testes

Números reais da execução final (etapa 2). Ambiente: .NET SDK 10, PostgreSQL 16, Node 24.

## Resultado geral

| Verificação | Resultado |
|---|---|
| `dotnet build` | 0 avisos, 0 erros |
| `dotnet test` | **315 testes, 315 aprovados, 0 falhas, 0 ignorados** |
| `dotnet list package --vulnerable --include-transitive` | nenhum pacote vulnerável (API e testes) |
| Front: `npm run typecheck` e `npm run build` | verdes, sem avisos |
| Front: `npm audit --omit=dev` | 0 vulnerabilidades |
| `scripts/verificar-schemas.mts` e `scripts/verificar-exportacao.mts` | todas as verificações passaram |
| `scripts/smoke.sh` contra a API real e o PostgreSQL | **63 verificações ok, 0 falhas**, com limpeza dos dados descartáveis |

Na linha de base da etapa 2 eram 85 testes; a etapa 1 terminou com 85 e a etapa 2 acrescentou 230.

## Testes da API por grupo

### Domínio (cálculo e regras), 134 testes

| Grupo | Testes | O que garante |
|---|---|---|
| `CalculoTests` | 23 | SAC e Price contra a fórmula independente (PMT em `double`), valores com 2 casas, soma das amortizações igual ao financiado, saldo final exatamente zero, bordas (taxa mínima e máxima, prazo 1 e 420, valor de R$ 100.000.000) |
| `ComparadorSistemasTests` | 10 | Caso calculado à mão (R$ 12.000, 1%, 2 meses), SAC com menos juros que Price, parcela do SAC decrescente e a do Price constante, mês de cruzamento, prazo de 1 mês, `saldoAposPagamento` |
| `CalculadoraCustosTests` | 14 | Caso calculado à mão de MIP, DFI, taxa e custos iniciais; CET igual à taxa de juros (tolerância 1e-8) sem custos, inclusive em 15% por 420 meses; seguros sem efeito no cronograma; CET indefinido quando a avaliação consome o financiado |
| `SimuladorReversoTests` | 3 | Fórmulas inversas com valores conhecidos, teto de R$ 100.000.000 |
| `AmortizacaoExtraDominioTests` | 45 | Aporte zero igual ao cronograma original (16 cenários), casos calculados à mão em SAC para reduzir prazo e reduzir parcela, saldo nunca negativo, último saldo zero, juros economizados que crescem com o valor e a antecipação, aporte maior que o saldo limitado, aporte no último mês sem efeito |
| `PerfilDominioTests` | 39 | Cada componente do score nos valores de fronteira, semáforo exato em 40 e 70, limites do banco e saudável, renda livre negativa, monotonicidade (varredura de 300 perfis), recomendação SAC ou Price, plano de ajuste conferido recalculando o cronograma, validação de configuração |

### Integração HTTP (WebApplicationFactory), 181 testes

| Grupo | Testes | O que garante |
|---|---|---|
| `ErrosEValidacaoTests` | 24 | Todo erro no envelope `{ success, message, data }` (400, 404, 409, 500 sem vazamento), limites de entrada nos valores de fronteira, e-mail normalizado e duplicado, 401 do JWT sem corpo, Swagger só em Development |
| `PermissoesTests` | 25 | Cada linha da matriz de permissões (anônimo, Usuario, Admin), usuário A não lê, edita nem apaga o B, role não alterável, senha forte, chave JWT curta, token antigo sem role tratado como Usuario |
| `SegurancaTests` | 10 | Limite de requisições (login 5, simulação 30, geral 100 por minuto, resposta 429 no envelope), corpo grande (413), CORS por configuração, cabeçalhos de segurança, HTTPS e HSTS |
| `AdminInicialTests` | 3 | Admin inicial só com e-mail novo; conta existente nunca é promovida (pré-sequestro) |
| `ComparacaoApiTests` | 15 | Rota de comparação, entradas inválidas, mesmo limite da simulação anônima, `ParametrosJson` e `VersaoCalculo`, detalhe que reproduz o resultado e simulação antiga sem JSON |
| `CustosApiTests` | 16 | Referências didáticas, regra "informado vale, ausente usa o padrão ou zero", custos absurdos retornam 400, detalhe idêntico mesmo depois de os padrões mudarem |
| `ReversaApiTests` | 23 | Ida e volta (simular o financiável devolvido dá a primeira parcela igual à máxima, em centavos), SAC financia menos que Price, monotonicidade em prazo e taxa, teto, entradas inválidas |
| `AmortizacaoExtraApiTests` | 16 | Rota de aporte, campos pedidos, aporte inválido, tipo e efeito sem diferenciar maiúsculas, mesmo limite anônimo |
| `PerfilApiTests` | 34 | 401 sem corpo, analisar sem salvar, criar, editar e apagar, isolamento entre usuários, limites de cada campo, e **nenhum dado do perfil nos logs** (captura de todos os logs, inclusive de erro 500) |
| `GestaoSimulacoesTests` | 15 | Excluir (dono, outro usuário 403, Admin), limite de 5 com a mensagem exata, limite configurável, 8 requisições simultâneas na quinta vaga resultando em exatamente 1 salva, comparar salvas (2 a 3, repetidos, outro usuário 403, inexistente 404) |

## Teste de fumaça (`scripts/smoke.sh`)

Roda com `curl` contra a API real, banco PostgreSQL migrado, e confere o código HTTP e o campo `success` de cada resposta. Cobre: rotas anônimas (simular, comparar, reversa, amortização extra, referências), cadastro (senha fraca, duplicado, role no corpo ignorado), login, perfil financeiro (analisar, salvar, editar, apagar), simulações salvas, comparar salvas, excluir, **limite de 5 com 12 requisições simultâneas** (o banco aceitou exatamente as 3 vagas restantes e recusou 9 com 409), permissões e limpeza. Resultado: 63 verificações ok, 0 falhas.

## O que os testes não cobrem

- A interface não tem teste visual automatizado (decisão do projeto). O front é verificado por tipos, build, validações dos formulários, exportação CSV, servidor de desenvolvimento compilando as páginas e pelo smoke da API que as telas usam.
- O limite de 5 simulações com requisições simultâneas é testado no provedor em memória (trava dentro do processo) na suíte e no PostgreSQL (trava de linha) pelo smoke.
- Não há teste de carga.
