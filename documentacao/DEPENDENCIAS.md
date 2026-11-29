# Dependências

Framework: **net10.0 (LTS)**. Pacotes 11.x existem, mas pertencem a outro framework: não foram usados.

## Projeto da API

| Pacote | Antes | Depois | Observação |
|--------|-------|--------|------------|
| BCrypt.Net-Next | 4.2.0 | 4.2.0 | |
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.8 | 10.0.8 | |
| Microsoft.AspNetCore.OpenApi | 10.0.7 | **removido** | Sem uso: o projeto usa Swashbuckle (nenhum `AddOpenApi`/`MapOpenApi`) |
| Microsoft.EntityFrameworkCore | 10.0.8 | 10.0.8 | |
| Microsoft.EntityFrameworkCore.Design | 10.0.8 | 10.0.8 | |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.1 | 10.0.1 | |
| Swashbuckle.AspNetCore | 10.1.7 | 10.1.7 | |
| **Microsoft.OpenApi** (transitivo) | 2.4.1 (**vulnerável, alta, NU1903**) | **2.13.1 (fixado)** | GHSA-v5pm-xwqc-g5wc |

## Projeto de testes

Versões que eram curingas (`17.*`, `2.*`, `10.0.*`) foram fixadas nas que já estavam sendo resolvidas: Microsoft.NET.Test.Sdk 17.14.2, xunit 2.9.3, xunit.runner.visualstudio 2.8.2, Microsoft.AspNetCore.Mvc.Testing 10.0.15. Foi adicionado `Microsoft.EntityFrameworkCore.Relational` 10.0.8 para eliminar o aviso MSB3277 (conflito 10.0.4 x 10.0.8).

## Resultado

- `dotnet build`: 0 avisos, 0 erros.
- `dotnet list package --vulnerable --include-transitive`: nenhum pacote vulnerável nos dois projetos.

# Frontend (etapa 2)

Gerenciador: npm. Antes: React 18.3, Vite 6.4, TypeScript 5.9, Recharts 2.15, Tailwind 4.3.0, Zod 3.25, lucide-react 0.468. O `typecheck` já **falhava na linha de base**: `tsconfig.json` tinha `"ignoreDeprecations": "6.0"`, valor inválido para o TypeScript 5.9 (erro TS5103). A opção foi removida.

## Processo

1. `npm update --save` (patches e minors em bloco): typecheck e build verdes.
2. Remoção de pacotes sem uso, conferida por busca nos imports de `src/` (e pelo grafo de imports a partir de `main.tsx`): componentes de `components/ui` não usados e os pacotes deles.
3. Cada major tentado **sozinho** (ou em par, quando um exige o outro), mantido só se `typecheck` e `build` passaram.
4. Toast unificado em `sonner`: o toast do shadcn (`@radix-ui/react-toast`, `toast.tsx`, `toaster.tsx`, `use-toast.ts`) foi removido.
5. Adicionado apenas `@fontsource-variable/inter` (fonte local, sem requisição ao Google Fonts).

## Majors

| Pacote | Antes | Depois | Resultado |
|--------|-------|--------|-----------|
| react, react-dom, @types/react, @types/react-dom (juntos) | 18.3 | 19.3 | mantido |
| vite + @vitejs/plugin-react (juntos) | 6.4 + 4.7 | 8.3 + 6.3 | mantido |
| typescript | 5.9.3 | 7.0.2 | mantido, com ajuste no `tsconfig` (removido `baseUrl`; `paths` passou a `./src/*`) |
| recharts | 2.15 | 3.11 | mantido |
| lucide-react | 0.468 | 1.77 | mantido |
| tailwind-merge | 2.6 | 3.7 | mantido |
| @types/node | 22 | 26 | mantido |
| zod (sozinho) | 3.25 | 4.6 | **revertido**: os formulários antigos usavam a API do zod 3 (`required_error`) |
| zod + @hookform/resolvers (juntos), depois da reescrita dos formulários | 3.25 + 3.10 | 4.6 + 7.0 | mantido. `npm audit --omit=dev`: 0 vulnerabilidades (o zod 3 tinha GHSA-mrhx-c7xc-m3w5, alta) |

## Removidos (sem uso)

Radix: accordion, aspect-ratio, avatar, context-menu, dropdown-menu, hover-card, menubar, navigation-menu, popover, scroll-area, slider, toast, toggle, toggle-group. Outros: `@tailwindcss/typography` (nenhuma classe `prose`), `cmdk`, `date-fns`, `embla-carousel-react`, `framer-motion`, `input-otp`, `react-day-picker`, `react-icons`, `react-resizable-panels`, `vaul`. Componentes `components/ui` removidos junto: accordion, aspect-ratio, avatar, breadcrumb, button-group, calendar, carousel, chart, command, context-menu, drawer, dropdown-menu, empty, field, hover-card, input-group, input-otp, item, kbd, menubar, navigation-menu, pagination, popover, resizable, scroll-area, sidebar, slider, spinner, textarea, toast, toaster, toggle, toggle-group.

## Resultado final do front

- `npm run typecheck` e `npm run build` verdes, sem avisos (o aviso de chunk acima de 500 kB do Vite 8 foi resolvido carregando todas as páginas sob demanda; o `__dirname` do `vite.config.ts` virou `import.meta.dirname`).
- `npm audit --omit=dev`: 0 vulnerabilidades.
- Única dependência adicionada na etapa: `@fontsource-variable/inter`.
