# Implementation Plan: Execução Segura de Consultas

**Branch**: `004-safe-query-execution` | **Date**: 2026-11-30 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/004-safe-query-execution/spec.md`

## Summary

Executar um `SELECT` escrito pelo usuário em uma conexão PostgreSQL com duas camadas de proteção:
validação da árvore sintática pelo analisador do próprio PostgreSQL e reescrita que restringe cada
tabela às colunas permitidas. A execução acontece em transação somente leitura, após conferir o
usuário do banco e a estrutura, com limites de tempo, linhas e tamanho, e cada tentativa é
registrada. Decisões em [research.md](./research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (backend); JavaScript ES2023 + JSX, React 19 (frontend)

**Primary Dependencies**: as das features anteriores, mais `pgsqlparser` 2.1.0

**Storage**: PostgreSQL 17 interno (uma tabela nova)

**Testing**: xUnit v3, Shouldly, Testcontainers.PostgreSql, WebApplicationFactory; Vitest + React
Testing Library

**Target Platform**: contêineres Linux amd64 (glibc), navegadores modernos

**Project Type**: aplicação web (API + SPA) self-hosted

**Performance Goals**: resultado de 1.000 linhas na tela em até 3 s além do banco (SC-005);
cancelamento em até 2 s (SC-003)

**Constraints**: 30 s no banco, 1.000 linhas, 5 MB, 10.000 caracteres por célula, comando de até
20.000 caracteres; nenhum dado de resultado em registros ou logs

**Scale/Scope**: uma conta; 1 tela nova; 1 operação de API; sem fila de execução

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Versão 4.1.0.

| Princípio | Avaliação | Status |
|---|---|---|
| I. SQL seguro | Só `SELECT` validado por árvore do dialeto (R1, R3); usuário somente leitura verificado e transação `READ ONLY` (R5, R6); timeout no comando e no banco, limite de linhas pelo backend (R7); escopo imposto por validação e reescrita (R2, R4); registro completo (R9). Verificações de catálogo pela exceção, fixas e registradas | ✅ |
| II. IA mediada | Sem IA. O comando executado é exibido (FR-018). O mesmo caminho servirá à IA | ✅ N/A |
| III. Clean Architecture | Árvore e dialeto só na `Infrastructure`; contexto `Querying`; um tipo por arquivo; nenhum nome terminado em `Query` ou `Command` | ✅ |
| IV. Extensibilidade | `ISqlValidator` e `ISqlExecutor` por tipo de banco; só PostgreSQL | ✅ |
| V. Testes | Coleção maliciosa para o validador (comentários, múltiplos comandos, CTE com escrita, funções perigosas, caixa e codificação); integração com PostgreSQL real para execução, timeout e limite de linhas | ✅ |
| VI. Usuário único e segredos | Exige a conta; senha decifrada só ao conectar; entrada validada | ✅ |
| VII. Async/cancelável | Cancelamento da requisição até o banco (R8) | ✅ |
| VIII. Observabilidade | Log estruturado e métricas de duração, recusas e tempos esgotados; exportação fica para a pilha de observabilidade | ✅ |
| IX. Custos de IA | Sem IA | ✅ N/A |
| X. Incremental/simplicidade | Uma operação de API, sem fila nem histórico na tela; a segunda camada se justifica por tornar o escopo independente da completude do validador | ✅ |
| Distribuição self-hosted | Migration aditiva; nenhuma configuração nova | ✅ |
| Quality gates | OpenAPI atualizado; revisão de segurança obrigatória (validador, acesso e credenciais), de preferência independente | ✅ |

**Riscos registrados**: a biblioteca do analisador ainda não foi executada (R1); visões podem expor
itens bloqueados (aceito, com aviso); visões criadas sobre tabelas internas não são detectadas (R6);
as chaves do Data Protection continuam sem cifra no banco interno.

**Pós-design (Fase 1)**: reavaliado. Nenhum caminho executa o texto do usuário sem validação e
reescrita. Complexity Tracking não é necessário.

## Project Structure

### Documentation (this feature)

```text
specs/004-safe-query-execution/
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
│   └── Querying/          # Entities/QueryRecord, Enums/ Errors/ Models/ (escopo, recusa,
│                          # comando validado, resultado), Policies/ (comparação de estrutura)
├── QueryAI.Application/
│   ├── Abstractions/
│   │   ├── Databases/     # Interfaces/ISqlValidator, ISqlExecutor
│   │   └── Persistence/   # Interfaces/IQueryRecordRepository
│   └── Querying/          # Services/QueryService, Requests/ Validations/ Dtos/
├── QueryAI.Infrastructure/
│   ├── Databases/         # Services/ (validador, reescrita, executor, verificações),
│   │                      # Policies/ (listas permitidas), Models/
│   └── Persistence/       # Configurations/ Repositories/ Migrations/
└── QueryAI.Api/
    └── Endpoints/         # QueryEndpoints

tests/
├── QueryAI.Infrastructure.Tests/      # novo: validador e reescrita
├── QueryAI.Domain.Tests/Querying/
├── QueryAI.Application.Tests/Querying/
└── QueryAI.Api.IntegrationTests/Querying/

web/src/
├── api/queries.js
├── components/ViewWarning.jsx
└── pages/Query/           # tela, resultado, mensagens
```

**Structure Decision**: mantém a solução, com o contexto `Querying` e um projeto de testes para a
`Infrastructure`.

**Arquivos existentes a ajustar**: `Directory.Packages.props`, `QueryAI.slnx`, `AppDbContext.cs`, os
`DependencyInjection.cs`, `Program.cs`, `ConnectionsPage.jsx`, `StructurePage.jsx`, `router.jsx`, a
varredura de autorização, `README.md`, `docs/installation.md` e a versão para `0.4.0`.

## Complexity Tracking

| Desvio | Por que é necessário | Alternativa mais simples rejeitada |
|---|---|---|
| O comando do usuário é lido com `NpgsqlCommand`, não com Dapper (restrição de tecnologia) | Pedir todos os valores como texto exige uma propriedade do comando do driver, o que dispensa tratar cada tipo | Dapper com conversão por tipo: falharia em tipos desconhecidos e exigiria código por tipo |
