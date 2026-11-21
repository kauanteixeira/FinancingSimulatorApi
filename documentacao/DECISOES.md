# Decisões

Registro das escolhas conservadoras feitas durante a refatoração.

1. **Sementes de teste já estavam em `FinancingSimulatorApi/SimuladorFinanciamentoApi.Tests/`**, então não foi preciso extrair o zip de `Claude outputs/`.
2. **Cálculo com cronograma exato e arredondamento só na exibição (Fase 3).** A primeira versão arredondava a parcela fixa do Price e a acumulava; em 360 meses a parcela rounded (R$ 2057,23 contra 2057,2251 exato) fazia a última parcela sair R$ 16 menor, por efeito composto. A versão final calcula o cronograma exato em `decimal`, mostra o saldo arredondado e define a amortização como a diferença entre dois saldos exibidos. Resultado: cada parcela difere do valor exato em menos de R$ 0,02 (juros e amortização arredondados), a soma das amortizações fecha o valor financiado e o saldo final é exatamente zero, sem "parcela de ajuste" grande. Totais são calculados a partir dos valores arredondados.
3. **Potência em `decimal` por multiplicação** em vez de `Math.Pow` convertido. Com valor R$ 100.000.000, 15% a.m. e 420 meses o fator (1,15^420, cerca de 3e25) cabe no decimal, e a fórmula do PMT foi escrita com `1/fator` para não estourar (teste `Sac_E_Price_Bordas`).
4. **`Parcela` continua sendo serializada diretamente** na resposta (sem `ParcelaResponseDto`): o JSON é idêntico e criar o espelho só duplicaria código. Revisitar se a etapa 2 mudar o formato.
5. **`TipoFinanciamento` continua `string` nos DTOs** (aceita `"SAC"`/`"PRICE"` sem diferenciar maiúsculas) e vira enum no domínio. Números (`"1"`) são rejeitados.
6. **Os modelos mudaram de namespace** (`Models` para `Domain`). O snapshot de migrations mantém os nomes antigos como texto; `dotnet ef migrations has-pending-model-changes` confirma que não há diferença e o snapshot será reescrito na próxima migration.
7. **Controllers sem `Async` no nome das actions** (convenção do ASP.NET); serviços com `Async`.
8. **Fim de linha:** arquivos antigos do projeto estão em CRLF e os recriados nesta refatoração em LF. Mistura cosmética, não normalizada para não gerar um diff enorme.
9. **Regra de negócio continua 400, não 422** (Fase 4), para não mudar o que o front já trata. Códigos usados: 200, 201 (cadastro), 400, 401, 403, 404, 409 (e-mail duplicado), 413, 429, 500.
10. **Cadastro responde 201** em vez de 200. O front só checa `response.ok`, então não quebra; registrado em `CONTRATO_API.md`.
11. **E-mail normalizado no DTO** (setter faz trim e minúsculas), por isso vale para cadastro, login e atualização sem repetir código. A comparação no banco usa `ToLower()` porque contas antigas podem ter e-mail com maiúsculas; os dados existentes **não são alterados** (nenhum UPDATE em massa). O índice único da Fase 5 é sensível a maiúsculas e só serve de rede de proteção; a unicidade "de verdade" vem da checagem no serviço.
12. **Mensagens de validação do framework em inglês** (JSON inválido, tipo errado, id de rota inválido) viram texto genérico em português ("O campo 'x' é inválido."), para não vazar detalhes técnicos de caminho e byte.
13. **Mensagem de e-mail duplicado** ("Este e-mail já está cadastrado.") permite descobrir se um e-mail existe via cadastro. Risco aceito: é inerente a cadastro sem confirmação por e-mail (registrado em `SEGURANCA.md`).
14. **Login sem tamanho mínimo de senha** (antes exigia 6): contas antigas precisam continuar entrando, e a política forte vale só para criação.
