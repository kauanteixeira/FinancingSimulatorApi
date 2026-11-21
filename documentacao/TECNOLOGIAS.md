# Tecnologias

Versões conferidas nos arquivos do projeto (`.csproj`, `package.json`) e nos pacotes instalados.

## Backend e dados

| Tecnologia | Versão | Para que serve | Por que foi escolhida |
|---|---|---|---|
| .NET e ASP.NET Core | 10 (LTS) | Framework da API web | Versão de suporte longo, bom desempenho e tipagem forte, que protege cálculos financeiros |
| C# | 14 | Linguagem da API | Tem o tipo `decimal`, exato para dinheiro (sem erros de ponto flutuante) |
| Entity Framework Core | 10.0.8 | Acesso a dados (ORM) e migrations | Mapeia entidades e versiona o esquema do banco por código |
| Npgsql (provider EF) | 10.0.1 | Conversa com o PostgreSQL | Provider oficial do EF para PostgreSQL, com suporte a `jsonb` |
| PostgreSQL | 16 (testado) | Banco relacional | Gratuito, robusto, transações e trava de linha para o limite de simulações |
| JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) | 10.0.8 | Autenticação por token | Padrão para APIs consumidas por SPA, sem sessão no servidor |
| BCrypt.Net-Next | 4.2.0 | Hash de senha | Hash lento com sal embutido, próprio para senhas |
| Swashbuckle (Swagger) | 10.1.7 | Documentação interativa da API | Permite testar as rotas com o botão Authorize (só em Development) |
| Microsoft.OpenApi | 2.13.1 | Modelo do OpenAPI usado pelo Swashbuckle | Fixado nesta versão por causa de uma vulnerabilidade na anterior |

## Testes

| Tecnologia | Versão | Para que serve | Por que foi escolhida |
|---|---|---|---|
| xUnit | 2.9.3 | Testes automatizados | Padrão do ecossistema .NET, simples para testes parametrizados |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.15 | Sobe a API inteira nos testes | Testa HTTP de verdade (rotas, filtros, envelope) sem servidor externo |
| EF Core InMemory | 10.0.8 | Banco em memória nos testes | Testes rápidos e isolados; a trava de banco é validada no PostgreSQL pelo smoke |

## Frontend

| Tecnologia | Versão | Para que serve | Por que foi escolhida |
|---|---|---|---|
| React | 19.3 | Interface em componentes | Ecossistema grande e modelo de componentes adequado a formulários e resultados |
| Vite | 8.3 | Servidor de desenvolvimento e build | Inicialização e build muito rápidos |
| TypeScript | 7.0 | Tipos no front | Pega erros de contrato com a API na compilação |
| Tailwind CSS | 4.3 | Estilos | Tokens de tema (claro e escuro) em variáveis CSS e estilos junto do componente |
| shadcn/ui com Radix UI | Radix 1.x a 2.x | Componentes acessíveis (diálogo, abas, seleção, etc.) | Acessibilidade por teclado e leitor de tela já resolvida; o código fica no projeto |
| Recharts | 3.11 | Gráficos | Gráficos declarativos em React, com tooltips e legendas |
| TanStack Query | 5.108 | Chamadas à API com cache | Cuida de carregamento, erro e cache sem estado manual |
| React Hook Form | 7.92 | Formulários | Validação por campo e bom desempenho |
| Zod | 4.6 | Validação de formulários | Mesmos limites da API, com mensagens em português |
| wouter | 3.13 | Rotas | Roteador mínimo, suficiente para as telas |
| lucide-react | 1.77 | Ícones | Conjunto leve e consistente |
| next-themes | 0.4 | Alternância de tema claro e escuro | Respeita a preferência do sistema |
| sonner | 2.0 | Avisos (toasts) | Notificações simples e acessíveis |
| Inter (`@fontsource-variable/inter`) | 5.3 | Fonte | Fonte legível para números, servida localmente (sem requisição a terceiros) |

## Infraestrutura de apoio

| Ferramenta | Para que serve |
|---|---|
| `dotnet-ef` 10.0.8 | Criar e aplicar migrations |
| `scripts/smoke.sh` | Teste de fumaça com `curl` e `python3`, contra a API real |
| `scripts/verificar-*.mts` | Verificação das regras do front com Node, sem instalar framework |
