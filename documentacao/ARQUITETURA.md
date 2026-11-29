# Arquitetura

## Camadas

O frontend só fala com a API por HTTP. Na API, os controllers são finos e delegam a serviços; as regras de negócio e os cálculos vivem em `Domain`, sem depender de EF nem de HTTP.

```mermaid
flowchart TB
    subgraph Front["Frontend (React, Vite)"]
        P["Páginas e componentes"]
        Q["TanStack Query (cache e estados)"]
        C["Cliente de API (envelope, erros, token)"]
        P --> Q --> C
    end

    subgraph API["API ASP.NET Core 10"]
        MW["Middleware: exceções, cabeçalhos, CORS, limite de requisições, JWT"]
        CT["Controllers (finos)"]
        SV["Services (interfaces)"]
        DM["Domain: cálculos, perfil, custos, entidades"]
        DT["Data: AppDbContext (EF Core)"]
        MW --> CT --> SV
        SV --> DM
        SV --> DT
    end

    DB[("PostgreSQL")]

    C -->|"HTTP + JSON (envelope success, message, data)"| MW
    DT --> DB
```

| Camada | Pasta | Responsabilidade |
|---|---|---|
| Middleware | `Middleware/`, `Configuration/` | Exceção vira envelope, cabeçalhos de segurança, CORS, limite de corpo e de requisições, autenticação e autorização |
| Controllers | `Controllers/` | Receber a requisição, pegar o usuário do token, chamar o serviço e devolver o envelope |
| Services | `Services/` | Orquestrar: validar regras entre campos, checar o dono do recurso, falar com o banco |
| Domain | `Domain/` | Cálculos (SAC, Price, CET, reversa, aportes), avaliação de perfil e entidades. Classes puras e testáveis |
| Data | `Data/`, `Migrations/` | `AppDbContext`, mapeamento (tipos, índices, cascata) e migrations |

## Padrão Strategy dos cálculos

Cada sistema de amortização é uma estratégia. O `SimuladorService` recebe todas as estratégias registradas e escolhe pelo tipo. A comparação, a reversa, o plano de ajuste do perfil e a amortização extra reaproveitam as mesmas estratégias. Um novo sistema entra criando uma classe e um valor no enum.

```mermaid
classDiagram
    class ISistemaAmortizacao {
        <<interface>>
        +TipoFinanciamento Tipo
        +CalcularParcelas(valorFinanciado, taxaMensal, prazoMeses) List~Parcela~
        +AmortizacaoExataDoMes(saldoAbertura, valorFinanciado, taxaMensal, prazoMeses, mes) decimal
    }
    class SacCalculator
    class PriceCalculator
    class SimuladorService {
        +Preparar(request) ParametrosSimulacao
        +Simular(parametros) SimulacaoResponseDto
        +Comparar(request) ComparacaoResponseDto
        +SimularReversa(request) ReversaResponseDto
        +SimularAmortizacaoExtra(request) AmortizacaoExtraResponseDto
    }
    class ICalculadoraCustos {
        <<interface>>
    }
    class ICalculadoraAmortizacaoExtra {
        <<interface>>
    }
    class IAvaliadorPerfil {
        <<interface>>
    }
    ISistemaAmortizacao <|.. SacCalculator
    ISistemaAmortizacao <|.. PriceCalculator
    SimuladorService o-- ISistemaAmortizacao : escolhe por tipo
    SimuladorService --> ICalculadoraCustos : parcela real e CET
    SimuladorService --> ICalculadoraAmortizacaoExtra : aportes
    IAvaliadorPerfil --> ISistemaAmortizacao : recomendação e plano de ajuste
```

## Autenticação (JWT)

O login devolve um token de 2 horas com o Id, nome, e-mail e perfil (role). O front guarda o token e o envia em todas as chamadas. Um 401 sem corpo (token ausente, inválido ou expirado) faz o front limpar a sessão e voltar ao login; um 401 com mensagem (credenciais erradas) só mostra o erro.

```mermaid
sequenceDiagram
    participant U as Usuário
    participant F as Frontend
    participant A as API
    participant D as PostgreSQL

    U->>F: e-mail e senha
    F->>A: POST /api/Auth/login
    A->>D: busca o usuário (e-mail em minúsculas)
    A->>A: BCrypt.Verify (com hash falso se o e-mail não existe)
    alt credenciais corretas
        A-->>F: 200 { success, data: { token } }
        F->>F: guarda o token
        F->>A: GET /api/Auth/me (Authorization: Bearer)
        A-->>F: 200 { userId, userName, userEmail, role }
    else credenciais erradas
        A-->>F: 401 { success: false, message }
    end
    Note over F,A: Token ausente ou expirado em rota protegida: 401 sem corpo, o front faz logout
```

## Fluxo de uma simulação salva

A simulação anônima só calcula. Para salvar, o usuário precisa estar logado e ter menos de 5 simulações; a checagem do limite e a inclusão acontecem na mesma transação, com a linha do usuário bloqueada.

```mermaid
sequenceDiagram
    participant F as Frontend
    participant C as SimulacaoController
    participant S as SimulacaoService
    participant M as SimuladorService
    participant D as PostgreSQL

    F->>C: POST /api/Simulacao/salvar (Bearer)
    C->>S: SimularESalvarAsync(request, usuarioId do token)
    S->>M: Preparar(request): valida e resolve os custos
    M-->>S: ParametrosSimulacao
    S->>M: Simular(parametros): cronograma, totais, CET
    S->>D: BEGIN e SELECT ... FOR UPDATE na linha do usuário
    S->>D: conta as simulações do usuário
    alt já tem 5
        S-->>C: ConflitoException
        C-->>F: 409 { success: false, message }
    else tem vaga
        S->>D: INSERT (colunas e ParametrosJson, VersaoCalculo 2)
        S->>D: COMMIT
        C-->>F: 200 { success, data: cronograma e totais }
    end
```

## Frontend

- Páginas carregadas sob demanda (`React.lazy`), com rotas do `wouter`.
- Dados da API por TanStack Query; formulários com React Hook Form e Zod (mesmos limites da API); o servidor sempre valida de novo.
- Tema claro e escuro por variáveis CSS (Tailwind 4) e `next-themes`; gráficos usam as mesmas variáveis.
- Tipos das respostas da API num arquivo só (`src/types/api.ts`).
