# Mapeamento do FinanVision (estado antes da refatoração)

Confirma a tabela de achados do `PROMPT_REFATORACAO.md` (seção 1) e acrescenta rotas, consumo pelo frontend e problemas novos. Estado verificado no commit `baseline-antes-refatoracao`.

## 1. Estrutura

- `FinancingSimulatorApi/SimuladorFinanciamentoApi/`: API ASP.NET Core, net10.0, PostgreSQL + EF Core, JWT, BCrypt, Swashbuckle.
- `FinanVisionFront/`: React + Vite (não alterado nesta etapa).
- Dois `.sln` (`FinancingSimulatorApi/` e dentro da pasta do projeto) e um `*.csproj.lscache` solto.
- Build inicial: sucesso, 2 avisos NU1903 (`Microsoft.OpenApi` 2.4.1).

## 2. Achados confirmados

| # | Achado | Confirmado em | Gravidade |
|---|--------|---------------|-----------|
| 1 | Sem perfis; qualquer autenticado lista, edita e apaga qualquer conta | `UsuariosController` (`[Authorize]` na classe, sem checagem de dono), `UsuarioService` | Crítica |
| 2 | E-mail duplicado aceito (verificação comentada em `UsuarioService.CriarUsuario`), senha mínima 6 | `CriarUsuarioDto`, `UsuarioService` | Alta |
| 3 | `ValorImovel` e `ValorEntrada` com teto `decimal.MaxValue`; valor enorme estoura `OverflowException` (500) | `SimulacaoRequestDto`, `PriceService` (cast para `decimal` do fator) | Alta |
| 4 | Swagger ativo em qualquer ambiente | `Program.cs` | Média |
| 5 | Token sem claim de role; sem rate limiting | `TokenService`, `Program.cs` | Alta |
| 6 | Validação de DataAnnotations devolve ProblemDetails sem `message` | `[ApiController]` padrão; front lê `data.message` | Média |
| 7 | `Microsoft.OpenApi` 2.4.1 vulnerável (NU1903) | `dotnet build` | Alta |
| 8 | `Simulacao.TaxaJuros` é `double` no modelo e `numeric` no snapshot | `Models/Simulacao.cs`, snapshot | Alta |
| 9 | `catch (Exception ex)` devolve `ex.Message`; `AtualizarUsuarioDto.Email` sem `[Required]` | `UsuariosController` | Média |
| 10 | `int.Parse` do claim repetido em 3 actions; `ObterUsuarioId` privado sem uso | `SimulacaoController` | Baixa |

## 3. Problemas novos encontrados

| # | Achado | Gravidade |
|---|--------|-----------|
| N1 | `LoginService` busca por e-mail sem normalizar (maiúsculas/espaços) e retorna rápido quando o usuário não existe (diferença de tempo revela e-mail cadastrado) | Média |
| N2 | `LoginUsuarioDto` exige senha de no mínimo 6 caracteres; com a nova política, login de contas antigas não pode ser barrado por tamanho | Baixa |
| N3 | `AtualizarUsuario` troca o e-mail sem checar duplicidade | Alta |
| N4 | CORS e origens fixos no código | Baixa |
| N5 | Sem limite de corpo de requisição, sem cabeçalhos de segurança, sem HSTS, cabeçalho `Server` exposto | Média |
| N6 | `Jwt:Key` não tem tamanho mínimo validado; falha só em tempo de execução se estiver ausente (`!`) | Média |
| N7 | `SimulacaoService.ObterDetalhesSimulacao` recalcula a simulação a cada leitura; o histórico não guarda parcelas (comportamento do produto, mantido) | Info |
| N8 | `TipoFinanciamento` é `string` comparada por `ToUpper` em dois lugares | Baixa |
| N9 | `Parcela` (modelo de domínio) é serializado direto no DTO de resposta | Baixa |
| N10 | Consultas de leitura sem `AsNoTracking`; sem tamanhos de coluna e sem índice único de e-mail | Média |
| N11 | `Parcela.SaldoDevedor` é saldo de abertura (limitação conhecida, mantida e registrada no roadmap) | Info |

## 4. Rotas (estado antes da refatoração)

Envelope: `{ success, message, data }`. JSON em camelCase.

| Verbo e rota | Entrada | Saída (`data`) | Autenticação atual | Usado pelo front |
|--------------|---------|----------------|--------------------|------------------|
| `POST /api/Auth/login` | `{ email, senha }` | `{ token }` | Anônimo | `Login.tsx` |
| `GET /api/Auth/me` | | `{ userId, userName, userEmail }` | JWT | `AuthContext.tsx` |
| `POST /api/Usuarios` | `{ nome, email, senha }` | `{ id, nome, email }` | Anônimo | `Register.tsx` |
| `GET /api/Usuarios` | | lista de `{ id, nome, email }` | JWT (qualquer um) | não |
| `GET /api/Usuarios/{id}` | | `{ id, nome, email }` | JWT (qualquer um) | não |
| `PUT /api/Usuarios/{id}` | `{ nome, email }` | `{ id, nome, email }` | JWT (qualquer um) | não |
| `DELETE /api/Usuarios/{id}` | | `null` | JWT (qualquer um) | não |
| `POST /api/Simulacao` | `{ valorImovel, valorEntrada, taxaJuros, prazoFinanciamento, tipoFinanciamento }` | `{ totalPago, totalJuros, totalAmortizado, parcelas[] }` | Anônimo | `Home.tsx` |
| `POST /api/Simulacao/salvar` | idem | idem | JWT | `Home.tsx` |
| `GET /api/Simulacao/historico` | | lista de `{ id, valorImovel, valorEntrada, prazoMeses, taxaJuros, sistemaAmortizacao, dataCriacao }` | JWT (só as próprias) | `History.tsx` |
| `GET /api/Simulacao/{id}` | | idem `POST /api/Simulacao` | JWT (só a própria, outra = 404) | `SimulationDetail.tsx` |

`parcelas[]`: `{ numero, valor, juros, amortizacao, saldoDevedor }`.

## 5. Comportamento do front que a API precisa respeitar

- `src/services/api.ts`: se `!response.ok` e o corpo tem `message`, mostra a mensagem; se for 401 **sem** `message`, limpa o token e vai para `/login`; senão mostra "Erro na requisição".
- Token em `localStorage` (`finanvision_token`), enviado como `Authorization: Bearer`.
- `AuthContext` chama `/api/Auth/me` ao carregar e usa `data` inteiro como `user`.
- Formulário de cadastro (Zod) exige senha com mínimo 6, o que a nova política vai rejeitar (ver `CONTRATO_API.md`).
