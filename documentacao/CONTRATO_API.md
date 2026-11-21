# Contrato da API (FinanVision)

Documento do contrato entre a API (`FinancingSimulatorApi`) e o frontend (`FinanVisionFront`) depois da refatoração. Base local: `http://localhost:5024`. JSON em camelCase. Autenticação: `Authorization: Bearer <token>`.

## Envelope

Toda resposta com corpo usa o envelope abaixo, inclusive erros (400, 403, 404, 409, 413, 429, 500):

```json
{ "success": true, "message": "texto legível", "data": { } }
```

Em erro: `success:false` e `data:null`. **Exceção intencional:** o 401 gerado pelo middleware JWT (token ausente, inválido ou expirado) vem **sem corpo**. O frontend usa isso para limpar o token e ir para `/login`. O 401 de credenciais erradas no login vem com `message`.

## Códigos

| Código | Quando |
|--------|--------|
| 200 | Sucesso |
| 201 | Usuário criado |
| 400 | Validação ou regra de negócio (entrada maior ou igual ao imóvel, tipo inválido, último Admin) |
| 401 | Sem token ou token inválido (sem corpo); login com credenciais erradas (com `message`) |
| 403 | Autenticado sem permissão (envelope) |
| 404 | Recurso inexistente (ou simulação de outro usuário) |
| 409 | E-mail já cadastrado |
| 413 | Corpo da requisição acima de 32 KB |
| 429 | Limite de requisições por IP (cabeçalho `Retry-After`) |
| 500 | Erro interno (mensagem genérica; detalhes só no log do servidor) |

## Rotas

Perfil: **Anônimo** (sem token), **Usuario** (logado) e **Admin**. A matriz completa e os testes estão em `PERMISSOES.md`.

### Auth

| Rota | Perfil | Request | Response `data` | Erros |
|------|--------|---------|-----------------|-------|
| `POST /api/Auth/login` | Anônimo | `{ email, senha }` | `{ token }` (JWT, validade 2 h) | 400, 401 (`Credenciais inválidas.`), 429 (5 por minuto por IP) |
| `GET /api/Auth/me` | Usuario, Admin | | `{ userId (string), userName, userEmail, role }` | 401 |

O token carrega os claims de Id, nome, e-mail e role (`Admin` ou `Usuario`).

### Usuários

| Rota | Perfil | Request | Response `data` | Erros |
|------|--------|---------|-----------------|-------|
| `POST /api/Usuarios` | Anônimo | `{ nome (3 a 100), email (válido, até 254), senha }` | 201 `{ id, nome, email, role }` (sempre `Usuario`) | 400, 409 |
| `GET /api/Usuarios` | Admin | | lista de `{ id, nome, email, role }` | 401, 403 |
| `GET /api/Usuarios/{id}` | Usuario (só o próprio), Admin (qualquer) | | `{ id, nome, email, role }` | 401, 403, 404 (só Admin) |
| `PUT /api/Usuarios/{id}` | Usuario (só o próprio), Admin (qualquer) | `{ nome, email }` (ambos obrigatórios; `role` e `id` no corpo são ignorados) | `{ id, nome, email, role }` | 400, 401, 403, 409 |
| `DELETE /api/Usuarios/{id}` | Admin | | `null` | 401, 403, 404, 400 (último Admin) |

Regras: e-mail com espaços e maiúsculas é normalizado (trim e minúsculas) e único sem diferenciar maiúsculas. Política de senha no cadastro: 8 a 72 bytes, com maiúscula, minúscula, número e caractere especial.

### Simulação

Corpo de `SimulacaoRequest` (todos obrigatórios):

| Campo | Tipo | Regra |
|-------|------|-------|
| `valorImovel` | decimal | 1 a 100.000.000 |
| `valorEntrada` | decimal | 0 a 100.000.000 e **menor** que `valorImovel` |
| `taxaJuros` | decimal | **Percentual ao mês** (1 = 1% a.m.), 0,01 a 15 |
| `prazoFinanciamento` | inteiro | 1 a 420 (meses) |
| `tipoFinanciamento` | texto | `"SAC"` ou `"PRICE"`, sem diferenciar maiúsculas |

`SimulacaoResponse`: `{ totalPago, totalJuros, totalAmortizado, parcelas: [{ numero, valor, juros, amortizacao, saldoDevedor }] }`. Valores monetários com 2 casas decimais. `saldoDevedor` é o saldo **de abertura** (antes de abater a amortização da parcela).

| Rota | Perfil | Request | Response `data` | Erros |
|------|--------|---------|-----------------|-------|
| `POST /api/Simulacao` | Anônimo, Usuario, Admin | `SimulacaoRequest` | `SimulacaoResponse` | 400, 429 (30 por minuto por IP) |
| `POST /api/Simulacao/salvar` | Usuario, Admin | `SimulacaoRequest` | `SimulacaoResponse` (grava no histórico de quem pede) | 400, 401 |
| `GET /api/Simulacao/historico` | Usuario, Admin | | lista de `{ id, valorImovel, valorEntrada, prazoMeses, taxaJuros, sistemaAmortizacao, dataCriacao }`, só as de quem pede | 401 |
| `GET /api/Simulacao/{id}` | Usuario (só a própria, outra = 404), Admin (qualquer) | | `SimulacaoResponse` (recalculada) | 401, 404 |
| `GET /api/Simulacao/todas` | Admin | | lista de `{ id, usuarioId, valorImovel, valorEntrada, prazoMeses, taxaJuros, sistemaAmortizacao, dataCriacao }` (somente leitura) | 401, 403 |

Limite geral: 100 requisições por minuto por IP em qualquer rota.

## Mudanças em relação ao contrato anterior

### Aditivas (não quebram o front)

- `GET /api/Auth/me` ganhou `role`.
- Respostas de usuário ganharam `role`.
- Nova rota `GET /api/Simulacao/todas` (Admin).
- `POST /api/Usuarios` passou a responder **201** em vez de 200 (o front só checa `response.ok`).
- Erros de validação (400) agora vêm no envelope com `message` legível. Antes eram ProblemDetails sem `message`, e o front mostrava "Erro na requisição: Bad Request". **Melhora sem alteração no front.**
- Parcelas e totais saem com 2 casas decimais (antes 24 a 25). Diferença de até cerca de R$ 0,02 por parcela em relação ao valor matemático exato.

### Que exigem ajuste no frontend (breaking ou comportamento novo)

| Mudança | Telas afetadas | Ajuste sugerido (etapa de frontend) |
|---------|----------------|--------------------------------------|
| Nova política de senha (8 a 72 caracteres, maiúscula, minúscula, número e caractere especial). O formulário usa Zod com mínimo 6 e passa a ser mais permissivo que a API; a API devolve 400 com a mensagem. | `Register.tsx` | Trocar o schema de senha e mostrar as regras no formulário. `Login.tsx` pode continuar com mínimo 6 (contas antigas). |
| E-mail duplicado agora é **409** com `message` (antes cadastrava de novo). | `Register.tsx` | Nenhum obrigatório (a mensagem já aparece); opcional: destacar o campo e-mail. |
| Limite de 5 logins por minuto por IP: o 6º devolve 429 com `message` e `Retry-After`. | `Login.tsx` | Nenhum obrigatório; opcional: desabilitar o botão e mostrar a espera. |
| `valorImovel` e `valorEntrada` até 100.000.000; `valorImovel` mínimo 1 (o schema do front aceita a partir de 0,01 e não tem teto). | `SimulationForm.tsx` (usada em `Home.tsx`) | Alinhar o schema (mínimo 1, máximo 100.000.000). |
| 403 passa a existir (envelope com `message`) para rotas de Admin. | Nenhuma tela usa essas rotas hoje | Tratar 403 no `api.ts` ao criar telas de administração. |
| Rotas `/api/Usuarios` (listar, ler, editar) só para o próprio ou Admin. | Nenhuma tela usa hoje | Ao criar "meu perfil", chamar só com o próprio Id. |
| Token emitido antes da refatoração continua válido, mas sem role: é tratado como Usuario. | Todas | Nenhum |
| CORS por configuração: a origem do front em produção precisa estar em `Cors:Origins`. Em Development continuam liberados `localhost:3000` e `localhost:5173`. | Deploy | Configurar a URL do front no servidor |
| Swagger só em Development. | Nenhuma | Nenhum |

### Preservado

Rotas, nomes de propriedades JSON, tabelas e colunas, o 401 sem corpo do JWT, a semântica de `taxaJuros` (percentual ao mês) e de `saldoDevedor` (saldo de abertura), e o 401 com `message` do login errado.
