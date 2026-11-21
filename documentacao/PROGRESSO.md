# Progresso da refatoração

Branch: `refactor/organizacao-seguranca` (tag base: `baseline-antes-refatoracao`).

## Estado

- Fase atual: 3
- Concluídas: 0, 1, 2

## Fases

- [x] 0 Preparação
- [x] 1 Mapeamento
- [x] 2 Rede de segurança (testes)
- [ ] 3 Organização, nomes e tipos
- [ ] 4 Erros e padronização
- [ ] 5 Banco de dados
- [ ] 6 Perfis e permissões
- [ ] 7 Segurança da API
- [ ] 8 Dependências
- [ ] 9 Preparação para a etapa 2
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
