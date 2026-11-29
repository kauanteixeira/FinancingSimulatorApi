# Banco de dados

PostgreSQL com Entity Framework Core (Npgsql), mapeamento por Fluent API em `Data/AppDbContext.cs`.

## Diagrama entidade-relacionamento

```mermaid
erDiagram
    Usuarios ||--o{ Simulacoes : "tem (cascade)"
    Usuarios ||--o| PerfisFinanceiros : "tem um (cascade)"

    Usuarios {
        int Id PK
        varchar100 Nome
        varchar254 Email UK
        varchar100 SenhaHash
        varchar20 Role "Admin ou Usuario, padrao Usuario"
    }
    Simulacoes {
        int Id PK
        int UsuarioId FK
        numeric_18_2 ValorImovel
        numeric_18_2 ValorEntrada
        int PrazoMeses
        numeric_9_4 TaxaJuros "percentual ao mes"
        varchar10 SistemaAmortizacao "SAC ou PRICE"
        jsonb ParametrosJson "nulo nas antigas"
        int VersaoCalculo "1 antigas, 2 novas"
        timestamptz DataCriacao
    }
    PerfisFinanceiros {
        int Id PK
        int UsuarioId FK, UK
        numeric_18_2 RendaBruta
        numeric_18_2 RendaLiquida
        numeric_18_2 RendaAdicional
        numeric_18_2 DespesasFixas
        numeric_18_2 ParcelasDividas
        int TempoServicoMeses
        int TempoRegistroMeses
        numeric_18_2 ReservaFinanceira
        numeric_18_2 ObjetivoValorImovel "opcional"
        numeric_18_2 ObjetivoValorEntrada "opcional"
        numeric_9_4 ObjetivoTaxaJuros "opcional"
        int ObjetivoPrazoMeses "opcional"
        timestamptz DataAtualizacao
    }
```

## Chaves, índices e regras

| Tabela | Regra |
|---|---|
| `Usuarios` | Índice **único** em `Email`. A unicidade sem diferenciar maiúsculas é checada no serviço (contas antigas podem ter e-mail com maiúsculas); o índice protege contra cadastro simultâneo |
| `Simulacoes` | Chave estrangeira `UsuarioId` com `ON DELETE CASCADE` e índice em `UsuarioId`. O limite de 5 por usuário é aplicado no serviço, em transação com trava de linha |
| `PerfisFinanceiros` | Índice **único** em `UsuarioId` (um perfil por usuário) e `ON DELETE CASCADE`: apagar a conta apaga o perfil (dado pessoal sensível) |

Dinheiro é `numeric(18,2)` e taxa `numeric(9,4)`. Apagar um usuário apaga suas simulações e seu perfil por cascata no banco (verificado no PostgreSQL de teste).

## `ParametrosJson` e `VersaoCalculo`

O detalhe de uma simulação salva é **recalculado** (o cronograma não é guardado). Para o resultado não depender de regras que mudam com o tempo, a simulação salva guarda os **parâmetros efetivos** em `ParametrosJson` (valor, entrada, taxa, prazo, sistema e, se houver, os custos já resolvidos, com os valores de referência usados na hora). `VersaoCalculo` identifica a regra de cálculo: 1 para as simulações antigas (sem JSON, recalculadas pelas colunas) e 2 para as salvas a partir da etapa 2. Se a fórmula mudar um dia, a versão sobe e o cálculo antigo é mantido por versão.

## Histórico das migrations

| Migration | O que fez |
|---|---|
| `20260522194507_InitialCreate` | Tabelas `Usuarios` e `Simulacoes` |
| `20261121161220_AjustaTiposEIndiceUnicoDeEmail` | Tipos e tamanhos (`numeric(18,2)`, `numeric(9,4)`, textos com tamanho) e índice único de e-mail, com guarda SQL que falha com mensagem clara se existirem e-mails repetidos |
| `20261121161608_AdicionaRoleEmUsuario` | Coluna `Role` com padrão `Usuario` (usuários existentes viram `Usuario`) |
| `20261121165600_AdicionaParametrosJsonEVersaoCalculo` | `ParametrosJson` (jsonb, nulo) e `VersaoCalculo` (padrão 1) em `Simulacoes` |
| `20261121170331_AdicionaPerfilFinanceiro` | Tabela `PerfisFinanceiros` com índice único e cascata |

## Aplicando migrations com segurança

1. Faça backup: `pg_dump -Fc -f backup.dump NomeDoBanco`.
2. Confira os e-mails duplicados (sem diferenciar maiúsculas) antes da migration do índice único:
   `SELECT lower("Email"), count(*) FROM "Usuarios" GROUP BY lower("Email") HAVING count(*) > 1;`
3. Revise o SQL: `dotnet ef migrations script <migration anterior>`.
4. Aplique: `dotnet ef database update`.
5. Se precisar voltar, restaure o backup (`pg_restore`); verifique a restauração em um banco temporário antes de depender dela.
