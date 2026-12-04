# Tasks: Somente PostgreSQL

**Input**: Design documents from `specs/009-postgresql-only/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: obrigatórios (Princípio V da constituição).

**Organization**: por história. Trabalho direto na `main`, sem branch. Nenhum comentário em código e
um tipo por arquivo. As migrations anteriores e as specs 001 a 008 não são editadas.

> **2026-12-04**: T014 a T016 e a migration de remoção foram substituídas pela migration única
> `InitialCreate`, a pedido do usuário. T014 não se aplica mais.

## Phase 1: Setup

- [X] T001 Conferir com `git status` que a feature 008 e a logo já foram commitadas; se não, pedir ao usuário antes de continuar
- [ ] T002 Registrar a linha de base: `npm test` e `npm run lint` em `web/`, e `dotnet test QueryAI.slnx` em contêiner do SDK .NET 10, sobre uma cópia do projeto, com o socket do Docker para o Testcontainers

## Phase 2: User Story 1 - Cadastrar conexões somente PostgreSQL (Priority: P1) 🎯 MVP

**Goal**: SQL Server deixa de existir no backend, na interface e nos testes.

**Independent Test**: cadastrar, testar, editar e remover uma conexão PostgreSQL; nenhuma tela pede o
tipo; `"kind": "SqlServer"` é recusado.

### Tests (escrever antes e ver falhar)

- [X] T003 [P] [US1] Criar `tests/QueryAI.Api.IntegrationTests/Connections/UnsupportedDatabaseKindTests.cs`: com sessão, `"kind": "SqlServer"` em `POST /api/connections`, `PUT /api/connections/{id}` e nas rotas de teste de conexão responde 400 em ProblemDetails e não grava nada, conforme `contracts/openapi.yaml`
- [X] T004 [P] [US1] Em `web/src/pages/Connections/ConnectionFormPage.test.jsx`, `ConnectionEditPage.test.jsx` e `ConnectionsPage.test.jsx`: esperar formulário sem "Tipo de banco", porta 5432, envio com `kind: 'PostgreSql'`, lista sem selo de tipo e nenhum texto "SQL Server"
- [X] T005 [P] [US1] Remover as conexões `SqlServer` e os cenários que dependiam delas em `web/src/pages/Chat/chatTestApi.js`, `web/src/pages/Chat/ChatPage.test.jsx` (opção "Antigo"), `web/src/pages/Query/QueryPage.test.jsx` e `web/src/pages/Structure/StructurePage.test.jsx`

### Implementation: backend

- [X] T006 [US1] Apagar `src/QueryAI.Infrastructure/Databases/Services/SqlServerDatabaseProvider.cs`, seu registro em `src/QueryAI.Infrastructure/DependencyInjection.cs` e `Microsoft.Data.SqlClient` em `src/QueryAI.Infrastructure/QueryAI.Infrastructure.csproj` e `Directory.Packages.props`
- [X] T007 [US1] Em `src/QueryAI.Domain/Connections/Enums/DatabaseKind.cs`, deixar apenas `PostgreSql`; manter o campo `kind`, a coluna e as interfaces de provedor
- [X] T008 [P] [US1] Apagar `SqlServerFixture.cs` e `ExternalSqlServerDatabase.cs` em `tests/QueryAI.Api.IntegrationTests/Infrastructure/` e `tests/QueryAI.Api.IntegrationTests/Connections/SqlServerConnectionTestTests.cs` (antes, confirmar que os cenários equivalentes do PostgreSQL existem e acrescentar os que faltarem); remover `Testcontainers.MsSql` do `.csproj` dos testes e de `Directory.Packages.props`
- [X] T009 [P] [US1] Em `tests/QueryAI.Api.IntegrationTests/`, ajustar `Connections/ConnectionSecretLeakTests.cs` (só PostgreSQL, mantendo as verificações de vazamento), `Structures/StructureReadTests.cs` e `Structures/StructureScopeTests.cs`
- [X] T010 [P] [US1] Em `tests/QueryAI.Application.Tests/`, reescrever `Connections/ConnectionTestServiceTests.cs` com um só dublê de provedor; em `Questions/QuestionServiceTests.cs`, `Querying/QueryServiceTests.cs`, `Structures/StructureServiceReadTests.cs` e `Conversations/ChatServiceTests.cs`, alcançar o caso "sem suporte" montando o serviço sem o provedor correspondente
- [X] T011 [P] [US1] Em `tests/QueryAI.Domain.Tests/Connections/`, remover de `DatabaseConnectionCreateTests.cs` e `DatabaseConnectionStructureTests.cs` os casos de troca de tipo, mantendo os de endereço, porta, banco e usuário

### Implementation: interface

- [X] T012 [US1] Apagar `web/src/pages/Connections/databaseKinds.js`; em `connectionForm.js`, usar `kind: 'PostgreSql'` e porta `'5432'`; em `ConnectionFormPage.jsx`, remover o campo "Tipo de banco" e a lógica de porta por tipo, e usar a descrição "Cadastre um banco de dados PostgreSQL."
- [X] T013 [US1] Em `web/src/pages/Connections/ConnectionsPage.jsx`, remover o selo de tipo e as condições `kind === 'PostgreSql'` e ajustar o texto do estado vazio; em `web/src/pages/Chat/ChatThread.jsx`, remover o filtro por tipo

**Checkpoint**: testes da web e do backend passam.

## Phase 3: User Story 2 - Atualizar uma instância com conexões SQL Server (Priority: P2)

**Goal**: a atualização apaga as conexões SQL Server e preserva o resto.

**Independent Test**: banco na migration anterior com uma conexão de cada tipo; aplicar e conferir
`data-model.md`.

- [ ] T014 [US2] Criar `tests/QueryAI.Api.IntegrationTests/Connections/SqlServerRemovalMigrationTests.cs` e ver falhar: migrar até `20261130232013_AddConversations`, inserir por SQL uma conexão `SqlServer` e uma `PostgreSql` com estrutura e um registro de auditoria, aplicar as migrations e verificar que só a linha `SqlServer` saiu, o restante ficou e aplicar de novo não apaga nada
- [X] T015 [US2] Criar com `dotnet ef migrations add RemoveSqlServerConnections` (ver README) a migration em `src/QueryAI.Infrastructure/Persistence/Migrations/` e inserir em `Up` `DELETE FROM database_connections WHERE kind = 'SqlServer';`, com `Down` sem operação; o snapshot não deve ganhar mudança de esquema
- [X] T016 [US2] Em `docs/installation.md`, seção "Atualizar para uma nova versão", avisar que quem vem de versão anterior à 0.9.0 terá as conexões SQL Server e suas senhas apagadas, sem reversão exceto pelo backup

**Checkpoint**: teste da migration passa.

## Phase 4: Polish

- [X] T017 [P] Remover as demais menções a SQL Server em `docs/installation.md` (seção 6, instâncias nomeadas e nota de estrutura) e em `README.md` (status e testes, incluindo `QUERYAI_TEST_SQLSERVER`)
- [X] T018 [P] Emendar `.specify/memory/constitution.md` para 6.0.0 com o skill `speckit-constitution`: PostgreSQL é o único banco suportado; sai a permissão de manter o cadastro SQL Server; novos bancos continuam entrando por abstrações
- [X] T019 [P] Mudar a versão de 0.8.0 para 0.9.0 em `Directory.Build.props`, `docker-compose.yml`, `web/Dockerfile`, `src/QueryAI.Api/Dockerfile`, `web/vite.config.js` (`0.9.0-dev`), `web/package.json` e nas duas entradas do projeto em `web/package-lock.json`
- [ ] T020 Rodar `npm test`, `npm run lint` e `npm run build` em `web/`; `dotnet build` e `dotnet test QueryAI.slnx` em contêiner do SDK, sem socket do Docker, com `QUERYAI_TEST_POSTGRES` apontando para um PostgreSQL descartável (comprova SC-004); rodar a busca por menções do `quickstart.md`
- [X] T021 Registrar a revisão de segurança (credenciais apagadas, nada em log, validador de SQL intacto) em `specs/009-postgresql-only/security-review.md`
- [ ] T022 Executar os cenários de `specs/009-postgresql-only/quickstart.md` em instância descartável e anotar em `specs/009-postgresql-only/validation.md`; atualizar a instância do usuário só com autorização e depois de backup

## Dependencies & Execution Order

```text
T001 → T002 → (T003, T004, T005) → T006 → T007 → (T008–T011) → T012 → T013
     → T014 → T015 → T016 → (T017, T018, T019) → T020 → T021 → T022
```

A US2 depende da US1. Sem T015, uma instância com conexões SQL Server quebraria depois da US1, então
as duas são publicadas juntas.

## Parallel Opportunities

T003 a T005; T008 a T011; T017 a T019.

## Implementation Strategy

**MVP verificável**: T001–T013 (US1), apenas em desenvolvimento. **Publicável**: T001–T022.

**Pré-requisitos locais**: Node.js 24, Docker com as imagens do SDK .NET 10 e do PostgreSQL, e cerca
de 5 GB livres em disco.
