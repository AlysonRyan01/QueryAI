# Implementation Plan: Somente PostgreSQL

**Branch**: `main` (sem branch de feature) | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/009-postgresql-only/spec.md`

## Summary

Remover o provedor SQL Server, seus pacotes, testes e opções de interface. `DatabaseKind` e as
abstrações de provedor permanecem, com o único valor `PostgreSql`. Uma migration de dados apaga as
conexões SQL Server existentes. A constituição é emendada para 6.0.0 e o produto passa a 0.9.0.

## Technical Context

**Language/Version**: C# / .NET 10; JavaScript (React 19)

**Primary Dependencies**: saem `Microsoft.Data.SqlClient` e `Testcontainers.MsSql`; nada novo

**Storage**: PostgreSQL interno; uma migration somente de dados

**Testing**: `dotnet test` (unidade, arquitetura e integração com PostgreSQL real); Vitest; ESLint

**Target Platform**: contêineres Linux

**Project Type**: aplicação web (backend e frontend)

**Performance Goals**: N/A

**Constraints**: sem comentários no código; um tipo por arquivo; conexões PostgreSQL intactas

**Scale/Scope**: cerca de 4 arquivos removidos no backend e testes, 1 na web, e ajustes em torno de
20 arquivos

## Constitution Check

*GATE: avaliado antes da pesquisa e reavaliado depois do desenho, com o mesmo resultado.*

| Princípio | Avaliação |
|---|---|
| I. Execução de SQL segura | Validador, executor e leitura de catálogo do PostgreSQL não mudam. |
| II. IA mediada por ferramentas | Não afetado. |
| III. Clean Architecture | Só remove uma implementação; camadas e regras de arquivos mantidas. |
| IV. Abstrações de provedor | Atende hoje, pois o cadastro SQL Server é opcional ("PODEM permanecer"). As abstrações ficam. Emenda 6.0.0 retira a previsão. |
| V. Testes | Cenários que usavam SQL Server são reescritos ou removidos; teste novo para a migration. |
| VI. Self-hosted e segredos | A migration apaga credenciais SQL Server; nada é registrado em log. Atualização com perda declarada, ver abaixo. |
| VII. Assíncrono e resiliente | Não afetado. |
| VIII. Observabilidade | Sai o evento de log do provedor removido. |
| IX. Custos de IA | Não afetado. |
| X. Incremental e simples | Reduz código e dependências. |

**Gates**: aprovados com uma ressalva registrada em Complexity Tracking.

**Revisão de segurança**: exigida, pois credenciais são apagadas; registrar em `security-review.md`.

## Project Structure

### Documentation (this feature)

```text
specs/009-postgresql-only/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── openapi.yaml
│   └── ui-routes.md
├── checklists/
│   └── requirements.md
└── tasks.md             # criado por /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── QueryAI.Domain/Connections/Enums/DatabaseKind.cs                    # só PostgreSql
├── QueryAI.Infrastructure/Databases/Services/SqlServerDatabaseProvider.cs   # remover
├── QueryAI.Infrastructure/DependencyInjection.cs                       # remover registro
├── QueryAI.Infrastructure/QueryAI.Infrastructure.csproj                # remover pacote
└── QueryAI.Infrastructure/Persistence/Migrations/                      # migration de dados
Directory.Packages.props                                                # remover 2 pacotes

tests/
├── QueryAI.Api.IntegrationTests/Infrastructure/SqlServerFixture.cs          # remover
├── QueryAI.Api.IntegrationTests/Infrastructure/ExternalSqlServerDatabase.cs # remover
├── QueryAI.Api.IntegrationTests/Connections/SqlServerConnectionTestTests.cs # remover
└── demais testes que citam SqlServer                                        # reescrever

web/src/pages/
├── Connections/databaseKinds.js          # remover
├── Connections/ConnectionFormPage.jsx    # sem seletor de tipo
├── Connections/ConnectionsPage.jsx       # sem selo de tipo e sem condição por tipo
├── Connections/connectionForm.js         # porta padrão fixa
├── Chat/ChatThread.jsx                   # sem filtro por tipo
└── testes e dublês correspondentes

README.md, docs/installation.md, .specify/memory/constitution.md
arquivos de versão                        # 0.9.0
```

**Structure Decision**: estrutura existente; nenhuma pasta nova.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| A restrição de distribuição pede atualização sem perda de dados, e esta apaga conexões SQL Server | O pedido é retirar o suporte; um registro que não pode ser usado nem lido quebraria a listagem | Manter os registros ocultos exigiria conservar o tipo SQL Server no código, o oposto do pedido |
