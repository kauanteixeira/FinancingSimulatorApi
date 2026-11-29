# Funcionalidades

Todos os exemplos numéricos abaixo foram calculados pelo próprio sistema (chamando a API) com o mesmo cenário: **imóvel de R$ 400.000,00, entrada de R$ 80.000,00 (financiado R$ 320.000,00), juros de 0,9% ao mês, 360 meses**. Valores monetários são calculados em `decimal` e arredondados em centavos só para exibição; o último saldo de qualquer cronograma é exatamente zero.

Limites de entrada (valem para todas as simulações): valor do imóvel de R$ 1 a R$ 100.000.000; entrada de R$ 0 até menos que o valor do imóvel; taxa de 0,01% a 15% **ao mês**; prazo de 1 a 420 meses.

## Base: SAC e Price

- **SAC** (amortização constante): amortização = valor financiado / prazo. Juros do mês = saldo de abertura x taxa mensal. A parcela cai todo mês.
- **Price** (parcela fixa): PMT = PV x i / (1 - (1 + i)^-n), com i a taxa mensal em fração e n o prazo. Os juros do mês são o saldo de abertura x i e a amortização é PMT menos os juros.
- Cada parcela traz `saldoDevedor` (saldo de **abertura**, antes de pagar) e `saldoAposPagamento` (depois de pagar).

| Sistema | Primeira parcela | Última parcela | Total pago | Total de juros |
|---|---|---|---|---|
| SAC | R$ 3.768,89 | R$ 896,89 | R$ 839.840,00 | R$ 519.840,00 |
| Price | R$ 2.999,17 | R$ 2.999,17 | R$ 1.079.702,61 | R$ 759.702,61 |

## A. Comparação SAC x Price

- **Objetivo:** informar os dados uma vez e ver os dois sistemas.
- **Rota:** `POST /api/Simulacao/comparar` (anônima, mesmo limite de requisições da simulação anônima). Entrada: valor do imóvel, entrada, taxa e prazo (sem o sistema).
- **Regra:** calcula SAC e Price e resume. As diferenças são Price menos SAC (positivo significa que o Price custa mais). `mesCruzamento` é o primeiro mês em que a parcela do SAC fica menor que a do Price (nulo se isso nunca acontece, por exemplo prazo de 1 mês). `sistemaMenorCustoTotal` e `sistemaMenorParcelaInicial` valem "SAC", "Price" ou "Empate".
- **Exemplo:** o SAC custa R$ 239.862,61 a menos no total (diferença de juros igual). O Price começa com a menor parcela (R$ 2.999,17 contra R$ 3.768,89), mas a parcela do SAC passa a ser menor a partir da **parcela 98**.

## B. Capacidade de pagamento (perfil financeiro)

- **Objetivo:** dizer quanto de parcela o usuário suporta e se o financiamento que ele quer cabe, de forma explicável.
- **Rotas (exigem login; o dono é sempre o usuário do token):** `POST /api/Perfil/analisar` (não salva), `GET /api/Perfil`, `PUT /api/Perfil` (cria ou edita, um por usuário) e `DELETE /api/Perfil`.
- **Entrada:** renda bruta e líquida, renda adicional (opcional), despesas fixas, parcelas de dívidas, tempo de serviço e de registro (em meses), reserva (opcional) e, opcionalmente, o financiamento a avaliar. Não pede idade nem outros dados.
- **Regras (parâmetros em `appsettings`, seção `PerfilFinanceiro`):**
  - renda livre = renda líquida total menos despesas menos dívidas (pode ser negativa).
  - limite do banco = 30% da renda bruta total menos as parcelas de dívidas (mínimo 0).
  - limite saudável = 50% da renda livre (mínimo 0).
  - parcela máxima recomendada = o menor dos dois.
  - score de 0 a 100 = comprometimento da renda (peso 35) + endividamento (20) + estabilidade (25) + reserva (20). Cada componente é pontuado de 0 a 100% de forma linear entre um valor ideal e um limite.
  - semáforo: verde de 70 a 100, amarelo de 40 a 69, vermelho abaixo de 40; renda livre negativa é sempre vermelho.
  - com um financiamento a avaliar: recomenda SAC se a primeira parcela dele cabe; senão Price, se cabe; senão "Nenhum" e devolve um plano de ajuste (entrada adicional, prazo que caberia e imóvel máximo com a mesma entrada), conferido recalculando o cronograma.
- **Exemplo (perfil fictício):** renda bruta R$ 9.000, líquida R$ 7.500, despesas R$ 2.500, dívidas R$ 300, 30 meses de serviço, 72 de registro, reserva R$ 20.000. Resultado: renda livre R$ 4.700; limite do banco R$ 2.400; limite saudável R$ 2.350; **parcela máxima recomendada R$ 2.350**; score 100, semáforo verde. Para o imóvel de R$ 400.000 com R$ 80.000 de entrada, nem o SAC (R$ 3.768,89) nem o Price (R$ 2.999,17) cabem; o plano sugere R$ 69.264,31 de entrada adicional ou um imóvel de até R$ 330.735,69 com a mesma entrada (nem 420 meses resolvem). Para um imóvel de R$ 300.000, o Price (R$ 2.061,93) cabe e o SAC (R$ 2.591,11) não, então a recomendação é Price.
- **Privacidade:** os valores nunca vão para log (há teste), o perfil é apagado junto com a conta e o aviso fixo "Análise educacional baseada em regras simples. Não é aprovação de crédito e não substitui a análise de um banco." acompanha toda análise.

## C. Parcela real e CET

- **Objetivo:** mostrar o custo real além de juros e amortização.
- **Rotas:** o objeto opcional `custos` vale em `POST /api/Simulacao`, `/comparar` e `/salvar`. `GET /api/Referencias/custos` (anônima) devolve os padrões de referência didática, rotulados "referência didática, confirme com seu banco".
- **Regra:** por parcela, MIP = saldo de abertura x MIP%, DFI = valor do imóvel x DFI% e taxa de administração fixa. Seguros e taxa **não abatem** o saldo devedor. Padrões didáticos configuráveis: MIP 0,03% ao mês, DFI 0,012% ao mês, taxa R$ 25,00 ao mês, ITBI 2%, escritura e registro 1,5%, avaliação R$ 3.500,00. Campo informado vale; campo ausente usa o padrão se `usarReferenciaDidatica` for verdadeiro, senão zero.
- **CET:** taxa interna de retorno do fluxo (no mês 0 entra o valor financiado e sai a avaliação; nos meses 1 a n saem os encargos). ITBI e registro ficam fora do CET. O cálculo usa os valores exatos (sem arredondar no meio) e `double` só na TIR, resolvida por bisseção; `cetAnual = (1 + mensal)^12 - 1`.
- **Exemplo (padrões didáticos):**

| | Price | SAC |
|---|---|---|
| Primeira parcela real | R$ 3.168,17 | R$ 3.937,89 |
| CET ao mês | 0,9671% | 0,9753% |
| CET ao ano | 12,2422% | 12,3522% |

  No Price: seguro MIP R$ 25.323,36, DFI R$ 17.280,00, taxa R$ 9.000,00 no prazo; custos iniciais R$ 17.500,00 (ITBI R$ 8.000,00, registro R$ 6.000,00, avaliação R$ 3.500,00); entrada real necessária R$ 97.500,00; custo total da operação R$ 1.228.805,97.
- Os custos efetivos ficam em `ParametrosJson` da simulação salva, então o detalhe reproduz o mesmo resultado mesmo que os padrões mudem.

## D. Simulação reversa (quanto posso comprar)

- **Objetivo:** responder "quanto eu posso comprar?" a partir da parcela que cabe.
- **Rota:** `POST /api/Simulacao/reversa` (anônima). Entrada: parcela máxima, taxa mensal, prazo e entrada (opcional).
- **Fórmulas:** com i = taxa/100: Price, financiável = P x (1 - (1 + i)^-n) / i. SAC (a primeira parcela é a maior), financiável = P / (1/n + i). Imóvel máximo = financiável + entrada, limitado ao teto de R$ 100.000.000 (`limitadoAoTeto`). O resultado é conferido recalculando o cronograma: a primeira parcela nunca passa da parcela máxima.
- **Exemplo (parcela R$ 2.500,00, 0,9% ao mês, 360 meses, entrada R$ 80.000,00):** SAC financia R$ 212.264,15 (imóvel de até R$ 292.264,15); Price financia R$ 266.740,10 (imóvel de até R$ 346.740,10). O SAC financia menos para a mesma parcela inicial porque a parcela dele é a maior da série.
- Não há avisos de cota de financiamento nem de idade (decisão do projeto).

## E. Amortização extra

- **Objetivo:** mostrar quanto o usuário economiza se pagar a mais.
- **Rota:** `POST /api/Simulacao/amortizacao-extra` (anônima, sem estado). Entrada: os dados da simulação com o sistema, mais `amortizacaoExtra` com `tipo` (`Mensal` ou `Unica`), `valor`, `mesInicial` e `efeito` (`ReduzirPrazo` ou `ReduzirParcela`).
- **Regra:** o aporte do mês k abate o saldo depois de pagar a parcela k e é limitado ao saldo restante. **Reduzir prazo:** a parcela (Price) ou a amortização (SAC) originais continuam e o financiamento termina antes. **Reduzir parcela:** a cada mês a parcela é recalculada para o saldo e os meses restantes (Price, nova PMT; SAC, saldo dividido pelos meses restantes). Em aporte mensal com redução de parcela, como os aportes continuam, o saldo pode zerar um pouco antes do fim do prazo.
- **Exemplo (Price):** aporte mensal de R$ 500,00 desde o mês 1. Reduzindo o prazo: economia de **R$ 403.317,67** em juros e **166 meses** (novo prazo de 194 meses; total pago R$ 676.384,94 contra R$ 1.079.702,61). Reduzindo a parcela: economia de R$ 193.568,89, nova parcela inicial de R$ 2.994,49. No SAC, um aporte único de R$ 30.000,00 no mês 24 reduzindo o prazo economiza R$ 86.298,00 e 33 meses.

## F. Histórico, exclusão e comparação de simulações

- **Rotas (exigem login):** `POST /api/Simulacao/salvar`, `GET /api/Simulacao/historico`, `GET /api/Simulacao/{id}`, `DELETE /api/Simulacao/{id}` e `POST /api/Simulacao/comparar-salvas`.
- **Limite:** 5 simulações salvas por usuário (configurável). A sexta recebe 409 com "Você atingiu o limite de 5 simulações salvas. Exclua uma para salvar outra." A verificação e a inclusão ocorrem numa transação que bloqueia a linha do usuário, então requisições simultâneas na última vaga resultam em exatamente uma salva.
- **Excluir:** o dono exclui a própria (outra, 403); o Admin exclui qualquer uma.
- **Comparar salvas:** de 2 a 3 simulações do próprio usuário, com marcadores `menorTotalPago` e `menorPrimeiraParcela`.

## G. Gráficos e exportação

- **Gráficos (recharts):** parcela mês a mês (SAC contra Price), saldo devedor, juros contra amortização, composição do encargo com custos e saldo original contra saldo com aportes. Todos com legenda em texto, tooltip em R$ e eixos formatados.
- **CSV:** gerado no navegador, separador `;`, decimais com vírgula e BOM UTF-8 (abre direto no Excel em português do Brasil). Disponível no detalhe da simulação, na comparação SAC x Price, na comparação de salvas e na amortização extra.
- **Imprimir ou salvar PDF:** `window.print()` com folha de estilo própria: esconde navegação e botões, mantém resumo, gráficos e o cronograma completo, usa tema claro e acrescenta cabeçalho com marca e data.
