# Progresso da refatoração

Branch: `refactor/organizacao-seguranca` (tag base: `baseline-antes-refatoracao`).

## Estado

- Fase atual: 10
- Concluídas: 0, 1, 2, 3, 4, 5, 6, 7, 8, 9

## Fases

- [x] 0 Preparação
- [x] 1 Mapeamento
- [x] 2 Rede de segurança (testes)
- [x] 3 Organização, nomes e tipos
- [x] 4 Erros e padronização
- [x] 5 Banco de dados
- [x] 6 Perfis e permissões
- [x] 7 Segurança da API
- [x] 8 Dependências
- [x] 9 Preparação para a etapa 2
- [ ] 10 Verificação final
- [ ] 11 README
- [ ] 12 Commits finais

## Decisões

Ver `DECISOES.md`.

## Observações de ambiente

- dotnet 10.0.115, dotnet-ef 10.0.8, PostgreSQL local ativo (banco de teste `finanvision_teste`).
- Pasta `Claude outputs/` e `PROMPT_REFATORACAO.md` em `.git/info/exclude`.

## Notas da Fase 2

- 20 testes (19 verdes, 1 `Skip` ate a Fase 3: taxa 15% a.m. por 420 meses perde precisao com double/decimal).
- Os testes `ApiTests` ainda usam `WriteLine` (comportamento atual). Cada fase seguinte troca por `Assert` do comportamento correto.
- Aviso MSB3277 (conflito EF Relational 10.0.4 x 10.0.8) no projeto de testes: tratar na Fase 8.

## Notas da Fase 3

- 27 testes verdes. `has-pending-model-changes`: sem mudanças (achado 8 resolvido ao trocar `Simulacao.TaxaJuros` para `decimal`).
- Um único `.sln` em `FinancingSimulatorApi/`; `.lscache` removido e ignorado.
- Calculadores `SacCalculator`/`PriceCalculator` (Strategy) substituem `SacService`/`PriceService`.
- Limites de valor (1 a 100.000.000 etc.) ficam para a Fase 4; constantes já em `Configuration/LimitesSimulacao`.
- Tem de verificar na Fase 4: controllers ainda usam `catch (ArgumentException)`.

## Notas da Fase 4

- 49 testes verdes (`ErrosEValidacaoTests` cobre envelope, limites, 409, 404, 500 sem vazamento, 401 sem corpo, Swagger só em Development).
- `ApiTests` mantém só observações que viram Assert nas Fases 6 (permissões, role no token) e 7 (rate limit).
- Falta de logging de login (sem e-mail no log): entra na reescrita do `LoginService` da Fase 6.

## Notas da Fase 5

- Migration `AjustaTiposEIndiceUnicoDeEmail` validada em `finanvision_teste` (up, guarda de duplicados, up de novo). `has-pending-model-changes`: sem mudanças.
- `AsNoTracking` nas leituras (usuários, histórico, detalhes, login).
- Banco `finanvision_teste` existe no PostgreSQL local (criado por esta refatoração). Credenciais lidas em tempo de execução de `appsettings.json` por script fora do repositório, nunca impressas.

## Notas da Fase 6

- `PermissoesTests` prova cada linha da matriz (`PERMISSOES.md`).
- Migration `AdicionaRoleEmUsuario` aplicada em `finanvision_teste`: contas antigas viraram `Usuario`.
- JWT valida chave com 32 bytes ou mais e `ClockSkew` de 30 s na inicialização.
- Pendente de verificação real (Fase 10): cascata de exclusão no PostgreSQL e criação do Admin inicial contra o banco de teste.

## Notas da Fase 7

- 85 testes verdes (rate limit, corpo, CORS, cabeçalhos, HTTPS e HSTS em `SegurancaTests`; `AdminInicialTests`).
- Achado do security-guidance tratado: Admin inicial não promove conta existente (commit separado `fix(auth)`).
- Limites de rate limit e de corpo configuráveis (`RateLimiting:*`, `Seguranca:TamanhoMaximoCorpoBytes`); os testes gerais usam limites altos e `FabricaRateLimit` usa os padrões.

## Notas da Fase 8

- Build com 0 avisos; zero pacotes vulneráveis. Detalhes em `DEPENDENCIAS.md`.

## Notas da Fase 9

- `ROADMAP.md` e `CONTRATO_API.md` criados. Nenhum endpoint, entidade ou tela novos além de `GET /api/Simulacao/todas` (Fase 6).
