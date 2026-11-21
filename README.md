# FinanVision

Simulador educacional de financiamento imobiliário, com API em ASP.NET Core e frontend em React. Trabalho de conclusão de curso.

O usuário simula financiamentos pelos sistemas **SAC** e **Price**, compara os dois, descobre quanto de parcela cabe no próprio orçamento, vê o custo real (seguros, taxas e CET), calcula o imóvel máximo para uma parcela e mede quanto economiza pagando a mais. Tudo é educacional: não é oferta nem aprovação de crédito.

## Funcionalidades

| | Funcionalidade | O que faz |
|---|---|---|
| A | Comparação SAC x Price | Os dois sistemas lado a lado: total pago, juros, primeira e última parcela, mês em que a parcela do SAC passa a ser menor que a do Price |
| B | Capacidade de pagamento | Parcela máxima que cabe na renda, score de 0 a 100 explicado em quatro componentes, semáforo, recomendação SAC ou Price e plano de ajuste. O perfil pode ser salvo, editado e apagado |
| C | Parcela real e CET | Seguros (MIP e DFI), taxa de administração, custos iniciais (ITBI, registro, avaliação) e Custo Efetivo Total |
| D | Quanto posso comprar | Maior imóvel que uma parcela financia, em SAC e em Price |
| E | Amortização extra | Quanto se economiza com aporte mensal ou único, reduzindo o prazo ou a parcela |
| F | Histórico | Salvar até 5 simulações, excluir e comparar 2 ou 3 lado a lado |
| G | Gráficos e exportação | Gráficos do saldo, dos juros contra a amortização e do encargo; cronograma em CSV; impressão ou PDF |

Além disso: cadastro e login com JWT, perfis Admin e Usuario, senha forte, limite de requisições por IP e API com envelope de resposta único.

## Tecnologias

ASP.NET Core 10 (C#), Entity Framework Core 10 e PostgreSQL, JWT e BCrypt; React 19, Vite 8, TypeScript 7, Tailwind CSS 4, shadcn/ui (Radix), recharts, TanStack Query, React Hook Form e Zod 4. Testes com xUnit. Lista completa, com versões e motivos, em [documentacao/TECNOLOGIAS.md](documentacao/TECNOLOGIAS.md).

## Como rodar

### Pré-requisitos

- .NET SDK 10 (`dotnet --version` deve mostrar 10.x)
- PostgreSQL 14 ou mais novo, rodando localmente
- Node.js 24 e npm
- Ferramenta do Entity Framework na versão 10: `dotnet tool install --global dotnet-ef --version 10.0.8`

### 1. Banco de dados

```bash
createdb -U postgres SimuladorDb
```

### 2. Configuração da API (sem segredos no repositório)

Os segredos ficam nos User Secrets do .NET (fora do repositório). A partir da raiz do projeto:

```bash
cd FinancingSimulatorApi/SimuladorFinanciamentoApi
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=SimuladorDb;Username=postgres;Password=SUA_SENHA"
dotnet user-secrets set "Jwt:Key" "uma-chave-aleatoria-com-pelo-menos-32-caracteres"
dotnet user-secrets set "Jwt:Issuer" "FinanVisionApi"
dotnet user-secrets set "Jwt:Audience" "FinanVisionFront"
```

Para criar o primeiro Admin automaticamente na primeira subida (opcional, com um e-mail que ainda não esteja cadastrado e uma senha forte):

```bash
dotnet user-secrets set "Admin:Email" "admin@exemplo.com"
dotnet user-secrets set "Admin:Senha" "UmaSenha#Forte123"
```

`appsettings.Example.json` lista todas as chaves aceitas (JWT, Admin, CORS, limites, perfil financeiro e referências didáticas) sem valores reais. Variáveis de ambiente também funcionam (`Jwt__Key`, `ConnectionStrings__DefaultConnection`).

### 3. Migrations

```bash
dotnet ef database update
```

Antes de aplicar em um banco que já tem dados, faça backup (`pg_dump -Fc -f backup.dump SimuladorDb`) e leia [documentacao/BANCO_DE_DADOS.md](documentacao/BANCO_DE_DADOS.md).

### 4. API

```bash
dotnet run --launch-profile http
```

A API sobe em `http://localhost:5024`. O Swagger fica em `http://localhost:5024/swagger` (só em Development).

### 5. Frontend

```bash
cd FinanVisionFront
npm install
npm run dev
```

Abre em `http://localhost:5173`. Para apontar para outra API, defina `VITE_API_BASE_URL` antes de subir.

### Testes e verificações

```bash
cd FinancingSimulatorApi && dotnet test                       # 315 testes da API
cd FinanVisionFront && npm run typecheck && npm run build     # front
node --experimental-strip-types scripts/verificar-schemas.mts      # validações dos formulários
node --experimental-strip-types scripts/verificar-exportacao.mts   # exportação em CSV
scripts/smoke.sh                                              # teste de fumaça com a API rodando
```

O `scripts/smoke.sh` cria um usuário descartável e exercita todas as rotas; as instruções de uso estão no cabeçalho do arquivo.

## Estrutura de pastas

```text
FinanVision/
├── FinancingSimulatorApi/
│   ├── SimuladorFinanciamentoApi/        API (Controllers, Services, Domain, DTOs, Data, Migrations, ...)
│   ├── SimuladorFinanciamentoApi.Tests/  testes xUnit (domínio e integração HTTP)
│   └── SimuladorFinanciamentoApi.sln
├── FinanVisionFront/                     React + Vite (src/pages, src/components, src/hooks, src/lib, src/types)
├── scripts/                              smoke.sh e verificações do front
└── documentacao/                         documentação do projeto
```

## Documentação

Em [documentacao/](documentacao/): [funcionalidades](documentacao/FUNCIONALIDADES.md), [arquitetura](documentacao/ARQUITETURA.md), [banco de dados](documentacao/BANCO_DE_DADOS.md), [tecnologias](documentacao/TECNOLOGIAS.md), [segurança](documentacao/SEGURANCA.md), [contrato da API](documentacao/CONTRATO_API.md), [permissões](documentacao/PERMISSOES.md), [relatório de testes](documentacao/RELATORIO_TESTES.md), [roteiro da apresentação](documentacao/ROTEIRO_APRESENTACAO.md), [decisões](documentacao/DECISOES.md), [roadmap](documentacao/ROADMAP.md) e [dependências](documentacao/DEPENDENCIAS.md).

Capturas de tela da primeira versão da API (Postman, Swagger, DBeaver) continuam em `FinancingSimulatorApi/Assets Project/`, só como registro histórico.
