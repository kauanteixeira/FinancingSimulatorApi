# Roteiro de apresentação (7 a 10 minutos)

Os valores abaixo foram calculados pelo sistema e podem ser digitados como estão. Prepare antes: API e front rodando (veja o README), banco migrado, uma conta de teste criada (por exemplo `banca@exemplo.com` com senha `Banca#Demo123`) e o navegador em tela cheia. Mantenha o tema claro; mostre o escuro só no final, se sobrar tempo.

## Dados de exemplo

- **Imóvel:** R$ 400.000,00 | **Entrada:** R$ 80.000,00 | **Taxa:** 0,9% ao mês | **Prazo:** 360 meses
- **Perfil fictício:** renda bruta R$ 9.000,00, renda líquida R$ 7.500,00, despesas fixas R$ 2.500,00, dívidas R$ 300,00, 30 meses de serviço, 72 de registro, reserva R$ 20.000,00
- **Parcela para a reversa:** R$ 2.500,00 (com entrada de R$ 80.000,00)
- **Aporte:** R$ 500,00 por mês, desde o mês 1

## Sequência

| Tempo | Tela | O que fazer e dizer | Resultado esperado |
|---|---|---|---|
| 0:00 | Home (Simular) | Apresente em uma frase: "simulador educacional de financiamento, com SAC e Price, que explica cada número". Digite os dados do exemplo, sistema **SAC**, clique em Simular | Primeira parcela R$ 3.768,89, última R$ 896,89, total pago R$ 839.840,00, juros R$ 519.840,00 |
| 1:30 | Home | Troque para **Price** e simule de novo. Mostre o cronograma e a paginação | Parcela fixa de R$ 2.999,17, total pago R$ 1.079.702,61 |
| 2:30 | Comparar | Mesmos dados, sem escolher sistema. Mostre os selos "menor custo total" e "menor parcela inicial" e o gráfico | SAC custa R$ 239.862,61 a menos; parcela do SAC passa a ser menor a partir da **parcela 98** |
| 3:30 | Custos (na Simular) | Ative "Custos adicionais" e mostre o rótulo "referência didática, confirme com seu banco". Simule em Price | Parcela real R$ 3.168,17, CET de 12,24% ao ano, entrada real necessária R$ 97.500,00 |
| 4:30 | Capacidade de pagamento | Entre com a conta de teste. Preencha as 3 etapas com o perfil fictício e, na última, ative "Quero avaliar um financiamento" com os dados do imóvel. Analise | Parcela recomendada R$ 2.350,00, score 100, semáforo verde; mas o financiamento **não cabe**, e o plano de ajuste sugere entrada adicional de R$ 69.264,31 ou imóvel de até R$ 330.735,69 |
| 5:30 | Capacidade | Mude o imóvel do objetivo para R$ 300.000,00 e analise de novo. Salve o perfil | Recomendação Price (R$ 2.061,93 cabe, SAC R$ 2.591,11 não) |
| 6:15 | Quanto posso comprar | Clique em "Usar minha parcela recomendada" (R$ 2.350,00) ou digite R$ 2.500,00, 0,9% e 360 meses, entrada R$ 80.000,00 | SAC: imóvel de até R$ 292.264,15; Price: até R$ 346.740,10 |
| 7:00 | Amortização extra | Abra pelo link no resultado da Simular. Aporte mensal de R$ 500,00, **Reduzir prazo**, Price | Economia de R$ 403.317,67 em juros e 166 meses (novo prazo de 194 meses) |
| 8:00 | Histórico | Salve algumas simulações e abra o Histórico. Selecione duas e compare. Mostre o contador "X de 5" e, se quiser, o aviso de limite ao tentar salvar a sexta | Tabela lado a lado com o melhor destacado |
| 9:00 | Detalhe e exportação | Abra uma simulação: mostre os gráficos, **Exportar CSV** (abre no Excel) e **Imprimir ou salvar PDF** | Arquivo CSV com acentos corretos; pré-visualização de impressão limpa |

Se o tempo apertar, corte o histórico e a exportação e termine na amortização extra.

## Perguntas prováveis da banca

**1. Por que SAC e Price?** São os dois sistemas mais usados no financiamento imobiliário brasileiro e mostram um dilema real: o Price começa com parcela menor e custa mais no total; o SAC começa mais pesado e custa menos. Comparar os dois é o que ajuda o usuário a decidir.

**2. Como o CET é calculado?** É a taxa interna de retorno do fluxo: no mês 0 entra o valor financiado e sai a avaliação do imóvel; nos meses seguintes saem a parcela mais seguros e taxa de administração. Resolvo por bisseção até a precisão de 1e-14 e converto para taxa anual. ITBI e registro ficam de fora, porque são despesas de terceiros. Sem custos, o CET dá exatamente a taxa de juros, e isso está nos testes.

**3. Como a segurança funciona?** Senha com hash BCrypt e política forte; login por JWT de 2 horas; dois perfis (Admin e Usuario) com verificação de dono no serviço, não só no controller; limite de requisições por IP, limite de tamanho do corpo, CORS por configuração, cabeçalhos de segurança, erros sem vazar detalhes e dados do perfil financeiro nunca em log (há teste). Revisões de segurança automatizadas foram feitas a cada bloco.

**4. Por que o cálculo usa `decimal` e como evita erro de arredondamento?** `decimal` é exato para dinheiro. O cronograma é calculado em valores exatos e só arredondado para exibir; cada amortização é a diferença entre dois saldos arredondados, então a soma fecha o valor financiado e o último saldo é exatamente zero. Comparei com a fórmula independente nos testes.

**5. A análise de perfil é aprovação de crédito?** Não. É uma regra simples e explicável (limite de 30% da renda bruta e de 50% da renda livre, score em quatro componentes), com aviso fixo de que não substitui a análise de um banco. Não usa machine learning de propósito, para cada nota poder ser explicada.

**6. Quais as limitações conhecidas?** Os custos usam referências didáticas, não de um banco real; não há cota de financiamento (80% e 70%) nem restrição por idade, por decisão do projeto; o perfil de acesso vem do token (até 2 horas de defasagem); o limite de requisições é em memória, por instância; não há recuperação de senha nem confirmação de e-mail; e a interface não tem teste visual automatizado.

**7. Como garantem o limite de 5 simulações com vários acessos ao mesmo tempo?** A gravação roda numa transação que bloqueia a linha do usuário no PostgreSQL; a segunda requisição espera e relê a contagem. Testei com 12 requisições simultâneas contra 3 vagas: exatamente 3 passaram e 9 receberam 409.

**8. O que fariam a seguir?** Integrar os custos reais de um banco parceiro, mostrar a cota de financiamento e a idade como avisos opcionais, recuperação de senha e confirmação de e-mail, paginação nas listagens, tokens com renovação e testes visuais automatizados do front.
