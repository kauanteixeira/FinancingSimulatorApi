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
