# Convenções de código

## Nomes

- **Domínio em português**: `Usuario`, `Simulacao`, `Parcela`, `Financiamento`, `TipoFinanciamento`, `TaxaJuros`.
- **Sufixos técnicos em inglês**: `Service`, `Controller`, `Dto`, `Calculator`, `Request`, `Response`.
- **C#**: PascalCase para tipos e métodos, `_camelCase` para campos privados, `I` em interfaces, sufixo `Async` em métodos assíncronos dos serviços. Actions de controller não levam `Async` (convenção do ASP.NET).
- Verbos dos métodos em português (`CriarUsuarioAsync`, `ObterHistoricoAsync`, `AutenticarAsync`). Nada de misturar idiomas dentro do mesmo nome.
- Propriedades C# renomeadas preservam o JSON com `[JsonPropertyName]` (ex.: `MeResponseDto` expõe `userId`, `userName`, `userEmail`).

## Pastas (projeto `SimuladorFinanciamentoApi`)

| Pasta | Conteúdo |
|-------|----------|
| `Controllers/` | Finos: recebem, delegam ao serviço, devolvem o envelope |
| `Services/` | Interfaces `I...Service` e implementações |
| `Domain/` | Entidades, enum `TipoFinanciamento`, regras de negócio puras |
| `Domain/Calculo/` | Strategy `ISistemaAmortizacao`, `SacCalculator`, `PriceCalculator`, `MatematicaFinanceira` |
| `DTOs/Requests`, `DTOs/Responses` | Contratos de entrada e saída (`...RequestDto`, `...ResponseDto`) |
| `Configuration/` | Registro de DI, JWT e constantes de limites (`LimitesSimulacao`) |
| `Extensions/` | Métodos de extensão (`ClaimsPrincipalExtensions`) |
| `Data/`, `Migrations/` | EF Core |

Pastas `Middleware/` e `Validators/` entram nas fases em que passam a ter conteúdo.

## Dinheiro e taxa

- Tudo em `decimal`. Nenhum `double` em cálculo financeiro. Não existe `Math.Pow`: a potência é por multiplicação em `decimal` (`MatematicaFinanceira.Potencia`).
- `TaxaJuros` é **percentual ao mês** (1 = 1% a.m.). `Financiamento.TaxaMensal` converte para fração.
- Valores monetários com 2 casas, `MidpointRounding.AwayFromZero`.
- `Parcela.SaldoDevedor` é o saldo de **abertura** (limitação conhecida, no roadmap).

## Atributos de validação com decimal

`[Range(typeof(decimal), "0.01", "15", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]`. Sem as duas flags o ponto decimal quebra em servidores com cultura pt-BR.
