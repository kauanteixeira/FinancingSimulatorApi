# Contrato da API (FinanVision)

Contrato entre a API (`FinancingSimulatorApi`) e o frontend (`FinanVisionFront`) ao fim da etapa 2. Base local: `http://localhost:5024`. JSON em camelCase. Autenticação: `Authorization: Bearer <token>`.

**Regras de compatibilidade da etapa 2:** só mudanças **aditivas** (campos e rotas novos); nada foi renomeado nem removido; o envelope e o 401 sem corpo do JWT foram mantidos; `taxaJuros` continua sendo percentual **mensal** e `saldoDevedor` o saldo **de abertura**.

## Envelope

Todo corpo de resposta, inclusive de erro, usa:

```json
{ "success": true, "message": "texto legível", "data": { } }
```

Em erro: `success:false` e `data:null`. **Exceção intencional:** o 401 gerado pelo middleware JWT (token ausente, inválido ou expirado) vem **sem corpo**; o front usa isso para limpar a sessão e ir ao login. O 401 de credenciais erradas no login vem com `message`.

## Códigos

| Código | Quando |
|--------|--------|
| 200 | Sucesso |
| 201 | Usuário criado |
| 400 | Validação ou regra de negócio (campo inválido, entrada maior ou igual ao imóvel, tipo inválido, aporte fora da regra, ids repetidos, último Admin) |
| 401 | Sem token ou token inválido (sem corpo); login com credenciais erradas (com `message`) |
| 403 | Autenticado sem permissão (envelope) |
| 404 | Recurso inexistente (ou simulação de outro usuário, na leitura) |
| 409 | E-mail já cadastrado; limite de simulações salvas |
| 413 | Corpo da requisição acima de 32 KB |
| 429 | Limite de requisições por IP (cabeçalho `Retry-After`) |
| 500 | Erro interno (mensagem genérica; detalhes só no log do servidor) |

Limites de requisições por IP e por minuto: login 5; rotas anônimas de cálculo (`/api/Simulacao`, `/comparar`, `/reversa`, `/amortizacao-extra` e `/api/Referencias/custos`) 30 compartilhados; geral 100.

## Campos comuns

**`FinanciamentoRequest`** (base das simulações): `valorImovel` (1 a 100.000.000), `valorEntrada` (0 até menos que o imóvel), `taxaJuros` (% ao mês, 0,01 a 15), `prazoFinanciamento` (1 a 420 meses) e, opcional, `custos`.

**`custos`** (opcional): `usarReferenciaDidatica` (bool) e, todos opcionais, `mipPercentualMensal` (0 a 5), `dfiPercentualMensal` (0 a 5), `taxaAdministracaoMensal` (R$ 0 a 10.000), `itbiPercentual` (0 a 10), `registroPercentual` (0 a 10), `avaliacao` (R$ 0 a 100.000). Campo informado vale; ausente usa o padrão se `usarReferenciaDidatica`, senão zero.

**`SimulacaoResponse`**: `{ totalPago, totalJuros, totalAmortizado, custos, parcelas[] }`. `parcelas[]`: `numero`, `valor`, `juros`, `amortizacao`, `saldoDevedor` (abertura), `saldoAposPagamento` (novo), e, só com custos, `seguroMip`, `seguroDfi`, `taxaAdministracao`, `encargoTotal` (nulos sem custos). `custos` é nulo sem o objeto `custos` na entrada; com ele traz: `totalSeguroMip`, `totalSeguroDfi`, `totalTaxaAdministracao`, `totalPagoFinanciamento`, `itbi`, `registroEscritura`, `avaliacao`, `custosIniciais`, `custoTotalOperacao`, `entradaRealNecessaria`, `cetMensal` e `cetAnual` (em %, nulos se indefinidos), `referenciaDidatica` e `parametrosUsados`.

## Rotas

Perfil: **Anônimo**, **Usuario** (logado) e **Admin**. Matriz e testes em `PERMISSOES.md`.

### Auth

| Rota | Perfil | Request | Response `data` | Erros |
|------|--------|---------|-----------------|-------|
| `POST /api/Auth/login` | Anônimo | `{ email, senha }` | `{ token }` (JWT, 2 h) | 400, 401 (`Credenciais inválidas.`), 429 |
| `GET /api/Auth/me` | Usuario, Admin | | `{ userId (string), userName, userEmail, role }` | 401 |

### Usuários

| Rota | Perfil | Request | Response `data` | Erros |
|------|--------|---------|-----------------|-------|
| `POST /api/Usuarios` | Anônimo | `{ nome (3 a 100), email, senha }` | 201 `{ id, nome, email, role }` (sempre `Usuario`) | 400, 409 |
| `GET /api/Usuarios` | Admin | | lista de `{ id, nome, email, role }` | 401, 403 |
| `GET /api/Usuarios/{id}` | próprio ou Admin | | `{ id, nome, email, role }` | 401, 403, 404 (Admin) |
| `PUT /api/Usuarios/{id}` | próprio ou Admin | `{ nome, email }` (`role` e `id` no corpo são ignorados) | `{ id, nome, email, role }` | 400, 401, 403, 409 |
| `DELETE /api/Usuarios/{id}` | Admin | | `null` | 400 (último Admin), 401, 403, 404 |

Senha no cadastro: 8 a 72 bytes, com maiúscula, minúscula, número e caractere especial. E-mail normalizado (minúsculas, sem espaços) e único sem diferenciar maiúsculas.

### Simulação (cálculo, sem login)

| Rota | Request | Response `data` | Erros |
|------|---------|-----------------|-------|
| `POST /api/Simulacao` | `FinanciamentoRequest` + `tipoFinanciamento` (`"SAC"` ou `"PRICE"`, sem diferenciar maiúsculas) | `SimulacaoResponse` | 400, 429 |
| `POST /api/Simulacao/comparar` | `FinanciamentoRequest` | `{ sac: SimulacaoResponse, price: SimulacaoResponse, resumo }` | 400, 429 |
| `POST /api/Simulacao/reversa` | `{ parcelaMaxima (R$ 0,01 a 10.000.000), taxaJuros, prazoMeses, valorEntrada? }` | `{ sac, price }`, cada um com `valorFinanciavel`, `imovelMaximo`, `primeiraParcela`, `totalJuros`, `limitadoAoTeto` | 400, 429 |
| `POST /api/Simulacao/amortizacao-extra` | simulação com `tipoFinanciamento` + `amortizacaoExtra` (abaixo); `custos` é ignorado | ver abaixo | 400, 429 |
| `GET /api/Referencias/custos` | | `{ mipPercentualMensal, dfiPercentualMensal, taxaAdministracaoMensal, itbiPercentual, registroPercentual, avaliacao, rotulo }` | 429 |

`resumo` da comparação: `totalPagoSac`, `totalPagoPrice`, `totalJurosSac`, `totalJurosPrice`, `diferencaTotalPago` e `diferencaJuros` (Price menos SAC), `primeiraParcelaSac`, `primeiraParcelaPrice`, `ultimaParcelaSac`, `ultimaParcelaPrice`, `mesCruzamento` (nulo se nunca cruza), `sistemaMenorCustoTotal` e `sistemaMenorParcelaInicial` (`"SAC"`, `"Price"` ou `"Empate"`).

`amortizacaoExtra`: `{ tipo: "Mensal" | "Unica", valor (R$ 0,01 até o valor do imóvel), mesInicial (1 até o prazo), efeito: "ReduzirPrazo" | "ReduzirParcela" }` (sem diferenciar maiúsculas; "Única" é aceito). Resposta: `{ original: SimulacaoResponse, comAportes: { parcelas[], totalPago, totalJuros, totalAportes, prazo, novaParcelaInicial }, jurosEconomizados, mesesEconomizados, novoPrazo, totalPagoOriginal, totalPagoComAportes, novaParcelaInicial }`. Em `comAportes.parcelas[]`: `numero`, `valor` (parcela regular), `juros`, `amortizacao`, `amortizacaoExtra`, `saldoDevedor` (abertura) e `saldoAposPagamento` (fim do mês, depois do aporte).

### Simulação (histórico, exige login)

| Rota | Perfil | Request | Response `data` | Erros |
|------|--------|---------|-----------------|-------|
| `POST /api/Simulacao/salvar` | Usuario, Admin | igual a `POST /api/Simulacao` | `SimulacaoResponse` (grava no histórico de quem pede) | 400, 401, **409** (limite de 5 salvas) |
| `GET /api/Simulacao/historico` | Usuario, Admin | | lista de `{ id, valorImovel, valorEntrada, prazoMeses, taxaJuros, sistemaAmortizacao, dataCriacao }` (só as de quem pede) | 401 |
| `GET /api/Simulacao/{id}` | dono (outra = 404), Admin (qualquer) | | `SimulacaoResponse` (reproduz a salva, com custos) | 401, 404 |
| `DELETE /api/Simulacao/{id}` | dono, Admin (qualquer) | | `null` | 401, 403 (de outro usuário), 404 |
| `POST /api/Simulacao/comparar-salvas` | Usuario, Admin (só as próprias) | `{ ids: [2 ou 3 ids distintos] }` | `{ simulacoes: [{ id, dataCriacao, sistema, valorImovel, valorEntrada, taxaJuros, prazoMeses, primeiraParcela, totalPago, totalJuros, cetAnual, menorTotalPago, menorPrimeiraParcela }] }` | 400 (quantidade ou repetidos), 401, 403 (de outro usuário), 404 |
| `GET /api/Simulacao/todas` | Admin | | lista como o histórico, mais `usuarioId` | 401, 403 |

Mensagem do 409: "Você atingiu o limite de 5 simulações salvas. Exclua uma para salvar outra." O limite é configurável (`LimitesSimulacao:MaximoSimulacoesSalvasPorUsuario`).

### Perfil financeiro (exige login; sempre o do usuário do token)

| Rota | Request | Response `data` | Erros |
|------|---------|-----------------|-------|
| `POST /api/Perfil/analisar` | `PerfilRequest` (abaixo) | `Analise` (abaixo); não salva | 400, 401 |
| `GET /api/Perfil` | | `PerfilRequest` + `dataAtualizacao` | 401, 404 (ainda não salvou) |
| `PUT /api/Perfil` | `PerfilRequest` | perfil salvo (cria ou edita) | 400, 401 |
| `DELETE /api/Perfil` | | `null` | 401, 404 |

`PerfilRequest`: obrigatórios `rendaBruta`, `rendaLiquida`, `despesasFixas`, `parcelasDividas` (R$ 0 a 10.000.000), `tempoServicoMeses`, `tempoRegistroMeses` (0 a 600); opcionais `rendaAdicional`, `reservaFinanceira` (padrão 0) e `objetivo` `{ valorImovel, valorEntrada, taxaJuros, prazoMeses }` (mesmos limites da simulação; **o prazo do objetivo se chama `prazoMeses`**). A soma de cada renda com a renda adicional deve ser maior que zero.

`Analise`: `rendaBrutaTotal`, `rendaLiquidaTotal`, `rendaLivre`, `limiteBanco`, `limiteSaudavel`, `parcelaMaximaRecomendada`, `score` (0 a 100), `semaforo` (`"verde"`, `"amarelo"`, `"vermelho"`), `componentes[]` (`chave`, `nome`, `peso`, `pontos`, `descricao`), `pontosFortes[]`, `pontosAtencao[]`, `aviso`, `recomendacao` (nula sem objetivo: `sistema` `"SAC"`, `"Price"` ou `"Nenhum"`, `justificativa`, primeiras parcelas e juros dos dois, `cabeSac`, `cabePrice`) e `planoAjuste` (só quando nenhum cabe: `sistemaReferencia`, `entradaAdicionalNecessaria`, `prazoQueCabeMeses` (nulo se nem 420 bastam), `valorMaximoImovelMesmaEntrada`, `reservaCobreEntradaAdicional`, `resumo`).

## Exemplos

Comparação (resumo, cenário R$ 400.000, entrada R$ 80.000, 0,9% a.m., 360 meses):

```json
POST /api/Simulacao/comparar
{ "valorImovel": 400000, "valorEntrada": 80000, "taxaJuros": 0.9, "prazoFinanciamento": 360 }

200
{ "success": true, "message": "Comparação realizada com sucesso.",
  "data": { "sac": { }, "price": { },
    "resumo": { "totalPagoSac": 839840.0, "totalPagoPrice": 1079702.61, "diferencaTotalPago": 239862.61,
                "primeiraParcelaSac": 3768.89, "primeiraParcelaPrice": 2999.17,
                "mesCruzamento": 98, "sistemaMenorCustoTotal": "SAC", "sistemaMenorParcelaInicial": "Price" } } }
```

Erro de validação (envelope, mensagens juntas e legíveis):

```json
400
{ "success": false, "message": "O valor do imóvel deve estar entre R$ 1 e R$ 100.000.000. A taxa de juros deve estar entre 0,01% e 15% ao mês.", "data": null }
```

Limite de simulações salvas:

```json
409
{ "success": false, "message": "Você atingiu o limite de 5 simulações salvas. Exclua uma para salvar outra.", "data": null }
```

## Mudanças da etapa 2 em relação à etapa 1

Todas **aditivas**: rotas `comparar`, `reversa`, `amortizacao-extra`, `comparar-salvas`, `DELETE /api/Simulacao/{id}`, `/api/Perfil/*` e `/api/Referencias/custos`; campo `saldoAposPagamento` em cada parcela; objeto opcional `custos` nas simulações e o bloco `custos` (nulo por padrão) e campos de custo (nulos por padrão) na resposta; resposta 409 ao salvar acima do limite. Nenhuma tela antiga quebra. O front foi ajustado ao que a etapa 1 já exigia (política de senha, limites do formulário, tratamento de 403, 409 e 429).
