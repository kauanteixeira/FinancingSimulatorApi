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
