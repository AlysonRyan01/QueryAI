# Implementation Plan: Estrutura do Banco e Escopo de Consulta

**Branch**: `003-schema-scope` | **Date**: 2026-11-30 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/003-schema-scope/spec.md`

## Summary

Ler a estrutura legível de uma conexão PostgreSQL com uma consulta fixa de catálogo, em transação
somente leitura, guardar uma cópia no banco interno e permitir bloquear tabelas, visões e colunas.
A atualização mescla a leitura nova preservando os bloqueios. Decisões em
[research.md](./research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (backend); JavaScript ES2023 + JSX, React 19 (frontend)

**Primary Dependencies**: as das features anteriores, mais Dapper 2.1.100

**Storage**: PostgreSQL 17 interno (duas tabelas novas e dois campos em `database_connections`)

**Testing**: xUnit v3, Shouldly, Testcontainers.PostgreSql, WebApplicationFactory; Vitest + React
Testing Library

**Target Platform**: contêineres Linux amd64, navegadores modernos

**Project Type**: aplicação web (API + SPA) self-hosted

**Performance Goals**: estrutura com 1.000 tabelas navegável em até 10 s na primeira leitura
(SC-001); leitura externa limitada a 60 s

**Constraints**: nenhum dado de tabela é lido; SQL externo apenas fixo e de catálogo; senha nunca em
respostas ou logs; até 200.000 colunas por conexão

**Scale/Scope**: uma conta; dezenas de conexões; 1 tela nova; 4 operações de API

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Versão 4.1.0.

| Princípio | Avaliação | Status |
|---|---|---|
| I. SQL seguro | Só a exceção de leitura de catálogo: instruções fixas, sem dados de tabelas, transação somente leitura, timeouts, log e testes (R2, R3). Credencial somente leitura: ver ressalva | ✅ com ressalva |
| II. IA mediada | Sem IA. Nomes vindos do banco externo são guardados como dados e exibidos com escape | ✅ N/A |
| III. Clean Architecture | Contexto `Structures`, serviços chamados pelos endpoints, um tipo por arquivo | ✅ |
| IV. Extensibilidade | `ISchemaReader` por tipo; só PostgreSQL implementa, como manda o MVP | ✅ |
| V. Testes | Domínio, serviço, integração com PostgreSQL real (permissões, partições, tempo e volume) e frontend | ✅ |
| VI. Usuário único e segredos | Tudo exige a conta; senha decifrada só para ler; FluentValidation na entrada | ✅ |
| VII. Async/cancelável | Cancelamento até o driver, prazos explícitos, sem retry em operação interativa | ✅ |
| VIII. Observabilidade | Um log estruturado por leitura; sem credenciais | ✅ |
| IX. Custos de IA | Sem IA. A cópia da estrutura permitirá enviar só o necessário ao modelo | ✅ N/A |
| X. Incremental/simplicidade | Sem paginação, sem busca no servidor, sem cache externo | ✅ |
| Distribuição self-hosted | Migration aditiva automática; nenhuma configuração nova | ✅ |
| Quality gates | OpenAPI atualizado; revisão de segurança do controle de acesso antes do merge | ✅ |

**Ressalva do Princípio I**: ele também exige credencial somente leitura nas conexões externas. Hoje
isso é orientação na tela (feature 002), sem verificação. Aqui a transação somente leitura impede
escrita; a feature 004 precisa verificar a credencial antes de executar consultas.

**Pós-design (Fase 1)**: reavaliado. Nenhum endpoint recebe SQL nem devolve segredo; a ressalva
permanece. Complexity Tracking não é necessário.

## Project Structure

### Documentation (this feature)

```text
specs/003-schema-scope/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── openapi.yaml
│   └── ui-routes.md
├── checklists/requirements.md
└── tasks.md             # gerado por /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── QueryAI.Domain/
│   ├── Structures/        # Entities/ (DatabaseObject, DatabaseColumn), Enums/ Errors/
│   │                      # Models/ (itens observados, resumo), Policies/ (mesclagem)
│   ├── Connections/       # DatabaseConnection ganha data da leitura e desatualizada
│   └── Auditing/          # ConnectionScopeChanged
├── QueryAI.Application/
│   ├── Abstractions/
│   │   ├── Databases/     # Interfaces/ISchemaReader, Models/SchemaReadResult
│   │   └── Persistence/   # Interfaces/IDatabaseStructureRepository
│   └── Structures/        # Services/StructureService, Requests/ Validations/ Dtos/
├── QueryAI.Infrastructure/
│   ├── Databases/         # Services/PostgreSqlSchemaReader, Models/ (linha do catálogo)
│   └── Persistence/       # Configurations/ Repositories/ Migrations/
└── QueryAI.Api/
    └── Endpoints/         # StructureEndpoints

tests/
├── QueryAI.Domain.Tests/Structures/
├── QueryAI.Application.Tests/Structures/
└── QueryAI.Api.IntegrationTests/Structures/

web/src/
├── api/structure.js
└── pages/Structure/       # tela, linha de objeto, filtro, mensagens
```

**Structure Decision**: mantém a solução atual, com um contexto novo `Structures`.

**Arquivos existentes a ajustar**: `Directory.Packages.props`, `DatabaseConnection.cs`,
`SecurityEventType.cs`, `AppDbContext.cs`, os `DependencyInjection.cs`, `Program.cs`,
`ConnectionsPage.jsx`, `router.jsx`, `ExternalPostgresDatabase.cs`, a varredura de autorização,
`README.md`, `docs/installation.md` e a versão para `0.3.0`.

## Complexity Tracking

Nenhuma violação a justificar.
