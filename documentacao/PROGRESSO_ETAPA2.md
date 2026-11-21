# Progresso da etapa 2

Branch de trabalho: `feature/etapa2-funcionalidades` (criada a partir do `main` depois do merge de `refactor/organizacao-seguranca`).
Tags: `baseline-antes-etapa2` (antes do merge), `refatoracao-concluida` (depois do merge).
**Se a sessão for interrompida, retomar a partir da primeira fase não marcada abaixo.**

## Linha de base (Fase 0)

| Item | Resultado |
|------|-----------|
| `dotnet build` | 0 avisos, 0 erros |
| `dotnet test` | 85 testes, todos verdes |
| `dotnet list package --vulnerable --include-transitive` | nenhum pacote vulnerável |
| Front `npm ci` | ok |
| Front `npm run build` | ok (vite, 1755 módulos) |
| Front `npm run typecheck` | **falhava** na linha de base: `tsconfig.json` tinha `"ignoreDeprecations": "6.0"`, valor inválido para o TypeScript 5.9.3 instalado (erro TS5103). Corrigido na Fase 5 |
| Backup do projeto | `~/Backups/FinanVision_etapa2_<data>/projeto/` (sem `node_modules`, `bin`, `obj`) |
| Backup do banco | dump no mesmo diretório, permissão 600. Restauração verificada em banco temporário (3 tabelas, 4 usuários, 1 simulação, hashes dos dados idênticos); banco temporário apagado |
| Banco de desenvolvimento antes da etapa | só a migration inicial aplicada (as migrations da refatoração ainda não tinham sido aplicadas) |

## Fases

- [x] Fase 0: preparação (sem commit; merge `dd752cb` no `main`)
- [x] Fase 1: A, comparação SAC x Price, `saldoAposPagamento`, `ParametrosJson` e `VersaoCalculo` (commit `86cf834`)
- [x] Fase 2: B, perfil financeiro e capacidade de pagamento (commit `9c58cbe`)
- [x] Fase 3: C, parcela real e CET (commit `cfbac18`)
- [x] Fase 4: D, simulação reversa (commit `aefa3db`)
- [x] Fase 5: front, marco 1 (commits `db6cd9c`, `c6e3501`, `e77744b`, `5a1985f`, `76bda4f`)
- [x] Fase 6: E, amortização extra (commit `dba81b3`)
- [x] Fase 7: F, excluir, limite de 5 e comparar salvas (commit `4c0058d`)
- [x] Fase 8: front, marco 2 (gráficos e exportação, G) (commits `3bd0e39`, `d047d46`)
- [x] Fase 9: documentação para a banca (commits `1901a8e`, `e766090`)
- [x] Fase 10: verificação final

## Registro por fase

### Fase 1

- Migration `AdicionaParametrosJsonEVersaoCalculo` revisada (só `ALTER TABLE ... ADD`), aplicada no banco de teste e no banco local de desenvolvimento (junto das duas migrations da refatoração que estavam pendentes). Dados do banco de desenvolvimento preservados (4 usuários, todos com perfil `Usuario`; 1 simulação, versão de cálculo 1).
- 110 testes verdes (25 novos).

### Fase 2

- Migration `AdicionaPerfilFinanceiro` revisada (tabela nova com `UNIQUE (UsuarioId)` e `ON DELETE CASCADE`), aplicada no banco de teste e no de desenvolvimento. Cascata confirmada no PostgreSQL de teste (apagar o usuário apagou o perfil).
- `SimuladorReverso` (domínio puro) foi criado aqui porque o plano de ajuste usa a mesma matemática; a Fase 4 só expõe o endpoint.
- 183 testes verdes (73 novos desde a Fase 1: 39 de domínio do perfil e 34 de integração, incluindo captura de logs).

### Fase 3

- Sem migration: os custos efetivos entram no `ParametrosJson` já existente.
- 213 testes verdes (30 novos: cálculo à mão, CET igual à taxa sem custos nos limites, seguros sem efeito no cronograma, reprodução do detalhe mesmo com padrões alterados).

### Fase 4

- Sem migration. `SimuladorReverso` já existia (criado na Fase 2 e reaproveitado pelo plano de ajuste); aqui entrou o endpoint e a conferência por recálculo.
- 239 testes verdes (26 novos: fórmulas conhecidas, ida e volta em 6 cenários e 2 sistemas, monotonicidade, teto, limites, rate limit).

### Fase 5

- Dependências do front (commit `db6cd9c`) e zod 4 (commit seguinte): ver `DEPENDENCIAS.md`.
- `npm run typecheck`, `npm run build` e `scripts/verificar-schemas.mts` verdes; o servidor de desenvolvimento serve `/` e compila `main`, `App` e as páginas novas sem erro.
- `scripts/smoke.sh` contra a API real (banco de teste, Admin descartável): **41 ok, 0 falhas**, limpeza completa.
- Revisão de segurança do Bloco 1 (skill de security review sobre o diff da branch): **nenhum achado com confiança alta**. Pontos examinados: dono do perfil sempre vindo do token (nenhuma rota recebe Id), DTOs sem Id nem Role, `ParametrosJson` gravado e lido só pelo servidor, ausência de `dangerouslySetInnerHTML` e de HTML montado a partir de texto da API no front, mensagens de erro exibidas como texto, scripts sem entrada externa. Riscos já conhecidos e aceitos continuam em `SEGURANCA.md` (token no `localStorage`, perfil lido do token por até 2 horas).

### Fase 6

- Sem migration (rota sem estado). 300 testes verdes (61 novos: aporte zero igual ao original em 16 cenários, casos calculados à mão em SAC para os dois efeitos, invariantes, monotonicidade, limites, rate limit compartilhado).

### Fase 7

- Sem migration. 315 testes verdes (15 novos, incluindo 8 requisições simultâneas na quinta vaga: exatamente 1 salva).
- A trava do PostgreSQL (transação com `SELECT ... FOR UPDATE` na linha do usuário) foi exercitada de verdade pelo `scripts/smoke.sh`: 12 requisições simultâneas contra as 3 vagas que restavam resultaram em exatamente 3 respostas 200 e 9 respostas 409, no banco de teste. O smoke inteiro: **63 ok, 0 falhas**, sem usuário descartável sobrando.

### Fase 8

- `npm run typecheck`, `npm run build` (sem avisos), `scripts/verificar-schemas.mts` e `scripts/verificar-exportacao.mts` verdes; o servidor de desenvolvimento compila as páginas novas sem erro.
- `scripts/smoke.sh` atualizado com as rotas das Fases 6 e 7 (amortização extra, comparar salvas, excluir, limite de 5 e concorrência): **63 ok, 0 falhas** contra o PostgreSQL de teste.
- Revisão de segurança do Bloco 2: ver o registro na seção da Fase 10.

### Fase 9

- Documentos escritos: `README.md`, `FUNCIONALIDADES.md`, `ARQUITETURA.md`, `BANCO_DE_DADOS.md`, `TECNOLOGIAS.md`, `RELATORIO_TESTES.md`, `ROTEIRO_APRESENTACAO.md`; atualizados `CONTRATO_API.md`, `SEGURANCA.md`, `ROADMAP.md`, `DECISOES.md`, `DEPENDENCIAS.md`.
- Os 5 diagramas Mermaid (camadas, Strategy, duas sequências e o ER) foram validados com o parser oficial do Mermaid, num diretório temporário fora do projeto.
- Todos os exemplos numéricos de `FUNCIONALIDADES.md` e do roteiro foram calculados chamando a API real.
- Ajuste achado ao coletar os exemplos: no aporte mensal com redução de parcela o saldo pode zerar antes do prazo; o texto da tela de amortização extra e a documentação foram corrigidos para explicar isso.

### Fase 10: verificação final

| Item | Resultado |
|---|---|
| `dotnet build` | 0 avisos, 0 erros |
| `dotnet test` | 315 testes, todos verdes |
| `dotnet list package --vulnerable --include-transitive` | limpo (API e testes) |
| Front `typecheck` e `build` | verdes, sem avisos; `npm audit --omit=dev`: 0 vulnerabilidades |
| `verificar-schemas.mts` e `verificar-exportacao.mts` | passaram |
| Migrations do zero | banco novo (`finanvision_smoke`) migrado com as 5 migrations; `has-pending-model-changes` sem mudanças; banco apagado depois |
| API e front juntos | API (Development) contra o banco novo e o Vite no mesmo ambiente: front serve `/` e compila as 10 páginas e o `main` sem erro; CORS libera a origem `localhost:5173` com `Authorization` e recusa outras |
| `scripts/smoke.sh` do zero | **63 verificações ok, 0 falhas**; usuário descartável apagado pelo Admin descartável |
| API contra o banco de desenvolvimento (somente leitura) | sobe, login inexistente responde 401 (a consulta usa as colunas novas), rotas anônimas 200, sem 5xx e sem escrita (continuam 4 usuários) |
| Segredos | `git grep` em arquivos versionados e no diff da etapa 2: nada (a única ocorrência é uma string fictícia de um teste); `appsettings.json` não está no repositório |
| Rotas anônimas | todas as de cálculo usam a política `simulacao` (30 por minuto); login usa a política `login`; o cadastro (`POST /api/Usuarios`, existente desde a etapa 1) fica sob o limite geral de 100 por minuto, que vale para todas as rotas |
| Logs | no smoke, 513 linhas de log da API: nenhum valor do perfil, senha ou token (os comandos do EF aparecem com `@p0='?'`, só nomes de coluna); teste automatizado também cobre o erro 500 |
| Travessões e emojis | nenhum nos arquivos alterados (busca por `—` e por emojis) |
| Revisão de segurança final (skill, diff completo da etapa 2) | **nenhum achado com confiança 8 ou mais** |
