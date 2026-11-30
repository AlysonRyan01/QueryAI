# Tasks: Estrutura do Banco e Escopo de Consulta

**Input**: documentos em `specs/003-schema-scope/`: [plan.md](./plan.md), [spec.md](./spec.md),
[research.md](./research.md), [data-model.md](./data-model.md), [contracts/](./contracts/),
[quickstart.md](./quickstart.md)

**Tests**: obrigatórios (constituição, Princípio V). Escreva os testes de cada história antes da
implementação e confirme que falham.

## Regras para todas as tarefas

- Nenhum comentário em código ou configuração (`CLAUDE.md`).
- Um tipo por arquivo, sem tipos aninhados, inclusive nos testes; namespace igual à pasta; nenhum
  arquivo solto na pasta do contexto (nomes de pasta: constituição, Princípio III).
- Nenhum tipo com nome terminado em `Query`, `Command`, `CommandHandler`, `QueryHandler` ou
  `Mediator`.
- Endpoints chamam o serviço da Application; o serviço valida a própria entrada com
  `ValidateToErrorAsync` e devolve `Result`/`Result<T>`.
- I/O assíncrono com `CancellationToken`; `TreatWarningsAsErrors` ligado; mensagens em português.
- No banco externo, somente as instruções fixas de research R2 e R3: nenhum SQL vindo de fora e
  nenhuma leitura de dados das tabelas.
- A senha da conexão nunca entra em resposta, mensagem de erro, log ou `record`.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode ser feita em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: US1, US2 ou US3

---

## Phase 1: Setup

- [X] T001 Adicionar `Dapper` 2.1.100 (grupo Infrastructure) em `Directory.Packages.props` e referenciá-lo em `src/QueryAI.Infrastructure/QueryAI.Infrastructure.csproj`
- [X] T002 Trocar a versão `0.2.0` por `0.3.0` em `Directory.Build.props`, `docker-compose.yml`, `src/QueryAI.Api/Dockerfile`, `web/Dockerfile`, `web/package.json` (com `npm version 0.3.0 --no-git-tag-version`) e `0.2.0-dev` por `0.3.0-dev` em `web/vite.config.js`

---

## Phase 2: Foundational (bloqueia as histórias)

- [X] T003 [P] Criar em `src/QueryAI.Domain/Structures/` os arquivos `Enums/DatabaseObjectKind.cs` (`Table`, `View`), `Enums/StructureReadStatus.cs` (`Succeeded`, `CredentialsRejected`, `Unreachable`, `CredentialsUnreadable`, `TimedOut`, `TooLarge`, `Failed`) e `Errors/StructureErrors.cs` (`NotSupported` = `structure_not_supported`, Conflict; `Changed` = `structure_changed`, Conflict; `ItemNotFound` = `structure_item_not_found`, NotFound), e adicionar `ConnectionScopeChanged` a `src/QueryAI.Domain/Auditing/Enums/SecurityEventType.cs`
- [X] T004 Criar em `src/QueryAI.Domain/Structures/` os modelos `Models/ObservedColumn.cs` (`Name`, `DataType`, `Ordinal`), `Models/ObservedObject.cs` (`Schema`, `Name`, `Kind`, `Columns`), `Models/StructureSummary.cs` (`AddedObjects`, `RemovedObjects`, `AddedColumns`, `RemovedColumns`, `DiscardedExclusions` como lista de nomes), `Models/StructureMergeResult.cs` (objetos a inserir, objetos a remover, resumo) e as entidades `Entities/DatabaseObject.cs` (`ConnectionId`; `SchemaName` e `Name` "varchar(128), obrigatório"; `Kind`; `IsExcluded` "padrão `false`"; coleção `Columns`; `SetExclusion` que informa se mudou) e `Entities/DatabaseColumn.cs` (`ObjectId`; `Name` até 128; `DataType` texto; `Ordinal`; `IsExcluded` padrão `false`; `SetExclusion`)
- [X] T005 Criar `tests/QueryAI.Domain.Tests/Structures/StructureMergeTests.cs` (cópia vazia insere tudo liberado; mantém `Id` e `IsExcluded` e atualiza espécie, tipo e posição; novo entra liberado; ausente é removido; comparação exata de nomes, inclusive só por caixa; contagens, sem contar colunas de objetos novos ou removidos; bloqueios descartados como `schema.objeto` e `schema.objeto.coluna`, inclusive colunas bloqueadas de objeto removido) e `DatabaseObjectExclusionTests.cs`
- [X] T006 Criar `src/QueryAI.Domain/Structures/Policies/StructureMerge.cs` conforme a tabela "Mesclagem" de data-model.md, com os métodos necessários em `DatabaseObject.cs` e `DatabaseColumn.cs`
- [X] T007 Adicionar a `src/QueryAI.Domain/Connections/Entities/DatabaseConnection.cs` `StructureReadAtUtc` (nulo = nunca lida), `StructureOutdated` (padrão `false`) e `MarkStructureRead(now)`, que grava a data e limpa a marca
- [X] T008 Criar `src/QueryAI.Application/Abstractions/Databases/Models/SchemaReadResult.cs` (`StructureReadStatus Status`, lista de `ObservedObject`), `Abstractions/Databases/Interfaces/ISchemaReader.cs` (`DatabaseKind Kind`, `ReadAsync(ConnectionAccess access, string password, CancellationToken)`) e `Abstractions/Persistence/Interfaces/IDatabaseStructureRepository.cs` (listar objetos com colunas de uma conexão, ordenados por schema e nome; obter objeto por id dentro da conexão; obter o objeto dono de uma coluna dentro da conexão; adicionar e remover objetos); acrescentar `Task<bool> ReloadAsync(DatabaseConnection connection, CancellationToken)` a `IDatabaseConnectionRepository.cs`
- [X] T009 Criar `DatabaseObjectConfiguration.cs` e `DatabaseColumnConfiguration.cs` em `src/QueryAI.Infrastructure/Persistence/Configurations/` (tabelas `database_objects` e `database_columns`; `kind` string varchar(10); índices únicos (`connection_id`, `schema_name`, `name`) e (`object_id`, `name`); FKs com exclusão em cascata), os `DbSet` em `Persistence/Contexts/AppDbContext.cs`, o padrão `false` de `structure_outdated`, `Persistence/Repositories/DatabaseStructureRepository.cs`, `ReloadAsync` em `DatabaseConnectionRepository.cs` e os registros em `src/QueryAI.Infrastructure/DependencyInjection.cs`; atualizar `tests/QueryAI.Application.Tests/Fakes/InMemoryDatabaseConnectionRepository.cs`
- [X] T010 Gerar a migration aditiva `AddDatabaseStructure` em `src/QueryAI.Infrastructure/Persistence/Migrations/` com o comando `dotnet ef` do `README.md` e conferir que não altera dados existentes

**Checkpoint**: solução compila, migration aplica e os testes anteriores passam (exceto o de contrato).

---

## Phase 3: User Story 1 - Ver a estrutura de um banco (Priority: P1) 🎯 MVP

**Goal**: ler uma conexão PostgreSQL, guardar a cópia e mostrar schemas, tabelas, visões e colunas.

**Independent Test**: abrir a estrutura do banco de e-commerce e ver o schema `loja` com tabelas,
visão, colunas e tipos.

### Tests for User Story 1

- [X] T011 [US1] Criar `tests/QueryAI.Application.Tests/Fakes/InMemoryDatabaseStructureRepository.cs` e `FakeSchemaReader.cs`, e `tests/QueryAI.Application.Tests/Structures/StructureServiceReadTests.cs`: primeira leitura grava cópia e data; falha ou prazo estourado (`TimedOut`) não grava nada; senha ilegível devolve `CredentialsUnreadable` sem chamar o leitor; conexão inexistente `connection_not_found`; tipo sem leitor `structure_not_supported`; `Get` não chama o leitor
- [X] T012 [P] [US1] Acrescentar `ExecuteAsync(sql)` com a conexão de administrador do banco externo em `tests/QueryAI.Api.IntegrationTests/Infrastructure/ExternalPostgresDatabase.cs` e criar `tests/QueryAI.Api.IntegrationTests/Structures/StructureReadTests.cs`: só o legível (permissão por tabela e por coluna, schema sem `USAGE` oculto, sem schemas internos); visão e visão materializada como `View`; tabela particionada como um único item; tipos formatados; `GET` antes da leitura vazio e depois com o banco indisponível devolve a cópia; `CredentialsRejected` e `Unreachable` sem gravar; conexão SQL Server recusada com `structure_not_supported`; remover a conexão apaga a cópia; senha ausente de respostas e logs; log com conexão, usuário, quantidades e resultado
- [X] T013 [US1] Criar `tests/QueryAI.Api.IntegrationTests/Structures/LargeStructureTests.cs` (SC-001): 1.000 tabelas lidas, gravadas e devolvidas pelo `GET` em até 10 s
- [X] T014 [P] [US1] Criar `web/src/pages/Structure/StructurePage.test.jsx` com `renderApp`: leitura disparada uma única vez quando `readAtUtc` é nulo, agrupamento por schema, objeto fechado que abre com colunas e tipos, data da leitura, mensagem de cada `status` de falha com "Tentar novamente", sem itens legíveis, `connection_not_found`, e link "Estrutura" só em conexões PostgreSQL

### Implementation for User Story 1

- [X] T015 [P] [US1] Criar `src/QueryAI.Infrastructure/Databases/Models/CatalogColumnRow.cs` e `src/QueryAI.Infrastructure/Databases/Services/PostgreSqlSchemaReader.cs`: instrução de research R2 como constante privada, Dapper com `CommandDefinition` e cancelamento; transação com `SET TRANSACTION READ ONLY` e `SET LOCAL statement_timeout = '55s'`, desfeita ao final; carregamento de tipos desligado, `Pooling=false`, `Timeout=10`, `CommandTimeout=55`, mesmas opções de SSL do provedor de teste; mais de 200.000 linhas → `TooLarge`; `28P01` → `CredentialsRejected`, rede → `Unreachable`, `57014` e timeout de comando → `TimedOut`, demais → `Failed`; logar SQL em `Debug` e das exceções só tipo e código; registrar como `ISchemaReader` em `src/QueryAI.Infrastructure/DependencyInjection.cs`
- [X] T016 [P] [US1] Criar em `src/QueryAI.Application/Structures/Dtos/` `StructureDto.cs`, `StructureObjectDto.cs`, `StructureColumnDto.cs`, `StructureSummaryDto.cs` e `StructureRefreshResultDto.cs` conforme `contracts/openapi.yaml`
- [X] T017 [US1] Criar `src/QueryAI.Application/Structures/Services/StructureService.cs` com `GetAsync` e `RefreshAsync` (research R3 e R9: prazo de 60 s com `CancellationTokenSource` ligado mais `WaitAsync`; lê fora de transação; depois usa `ReloadAsync`, responde `connection_not_found` se removida e `structure_changed` se o acesso mudou; aplica `StructureMerge`, `MarkStructureRead` e grava uma vez, tratando `DuplicateKeyException` e `ConcurrencyConflictException` como `structure_changed`; um log por leitura com `ConnectionId`, `UserId`, duração, objetos, colunas e status) e registrar em `src/QueryAI.Application/DependencyInjection.cs`
- [X] T018 [US1] Criar `src/QueryAI.Api/Endpoints/StructureEndpoints.cs` (grupo `/api/connections/{id:guid}/structure`, `RequireAuthorization`, `GET` e `POST /refresh`, com `Produces`/`ProducesProblem`) e mapear em `src/QueryAI.Api/Program.cs`
- [X] T019 [US1] Criar `web/src/api/structure.js` (get, refresh), `web/src/pages/Structure/StructurePage.jsx`, `StructureObjectItem.jsx` e `refreshMessages.js` (com `.module.css`) conforme `contracts/ui-routes.md`, desenhando colunas só dos objetos abertos; adicionar a rota `/conexoes/:id/estrutura` em `web/src/app/router.jsx` e o link "Estrutura" (só PostgreSQL) em `web/src/pages/Connections/ConnectionsPage.jsx`

**Checkpoint**: US1 funciona sozinha (quickstart, seção 1).

---

## Phase 4: User Story 2 - Definir o que pode ser consultado (Priority: P2)

**Goal**: bloquear e liberar tabelas, visões e colunas, com busca por nome.

**Independent Test**: bloquear uma tabela e uma coluna de outra, recarregar e ver os bloqueios;
liberar e confirmar.

### Tests for User Story 2

- [X] T020 [P] [US2] Criar `tests/QueryAI.Application.Tests/Structures/StructureServiceScopeTests.cs`: bloqueia e libera objeto e coluna; marcas independentes; item de outra conexão ou inexistente `structure_item_not_found`; `isExcluded` ausente é inválido; auditoria `ConnectionScopeChanged` com `connectionId`, `connectionName`, `item` e `isExcluded`; repetir o valor não grava nem audita; concorrência vira `structure_changed`
- [X] T021 [P] [US2] Criar `tests/QueryAI.Api.IntegrationTests/Structures/StructureScopeTests.cs`: `PUT` de objeto e coluna com 204, persistência, 400, 404, SQL Server recusado e evento gravado
- [X] T022 [P] [US2] Criar `web/src/pages/Structure/StructureScope.test.jsx`: marcar e desmarcar "Bloquear", colunas desabilitadas com a tabela bloqueada preservando a marca, erro volta o estado anterior, `structure_item_not_found` recarrega, busca sem diferenciar caixa por schema, objeto e coluna abrindo o objeto encontrado

### Implementation for User Story 2

- [X] T023 [US2] Criar `src/QueryAI.Application/Structures/Requests/ExclusionRequest.cs` (`bool? IsExcluded`) e `Validations/ExclusionRequestValidator.cs` ("Informe se o item está bloqueado."), e adicionar `SetObjectExclusionAsync` e `SetColumnExclusionAsync` a `StructureService.cs`
- [X] T024 [US2] Adicionar `PUT /objects/{objectId:guid}` e `PUT /columns/{columnId:guid}` (204) a `src/QueryAI.Api/Endpoints/StructureEndpoints.cs`
- [X] T025 [US2] Acrescentar `setObjectExclusion` e `setColumnExclusion` a `web/src/api/structure.js`, criar `web/src/pages/Structure/filterStructure.js` e adicionar a `StructurePage.jsx` e `StructureObjectItem.jsx` as caixas "Bloquear", a atualização do cache sem recarregar tudo e o campo de busca com `useDeferredValue`

**Checkpoint**: US1 e US2 funcionam (quickstart, seção 2).

---

## Phase 5: User Story 3 - Atualizar sem perder o escopo (Priority: P3)

**Goal**: atualizar preservando bloqueios, com resumo e aviso de estrutura desatualizada.

**Independent Test**: bloquear itens, criar, remover e renomear no banco externo, atualizar e
conferir bloqueios e resumo.

### Tests for User Story 3

- [X] T026 [P] [US3] Criar `tests/QueryAI.Application.Tests/Structures/StructureServiceRefreshTests.cs` e `tests/QueryAI.Domain.Tests/Connections/DatabaseConnectionStructureTests.cs`: resumo devolvido; falha mantém cópia e bloqueios; acesso alterado durante a leitura `structure_changed`; conexão removida durante a leitura `connection_not_found`; `Update` marca desatualizada só após uma leitura e ao mudar tipo, endereço, porta, banco ou usuário (não por nome, descrição, senha ou criptografia)
- [X] T027 [P] [US3] Criar `tests/QueryAI.Api.IntegrationTests/Structures/StructureRefreshTests.cs`: bloqueios preservados (SC-003), tabela e coluna novas liberadas, removidas e renomeadas descartadas com nomes no resumo, permissão revogada some, banco indisponível e chave de criptografia trocada mantêm a cópia, `outdated` após `PUT` da conexão e limpo após atualizar
- [X] T028 [P] [US3] Criar `web/src/pages/Structure/StructureRefresh.test.jsx`: botão "Atualizar" com carregamento, resumo com contagens e bloqueios descartados, falha mantendo a cópia, aviso de desatualizada e `structure_changed`

### Implementation for User Story 3

- [X] T029 [US3] Em `src/QueryAI.Domain/Connections/Entities/DatabaseConnection.cs`, fazer `Update` marcar `StructureOutdated` conforme research R8
- [X] T030 [US3] Criar `web/src/pages/Structure/RefreshSummary.jsx` e adicionar a `StructurePage.jsx` o botão "Atualizar", o aviso de desatualizada, o resumo e o tratamento de `structure_changed`

**Checkpoint**: as três histórias funcionam (quickstart, seção 3).

---

## Phase 6: Polish

- [X] T031 [P] Atualizar `tests/QueryAI.Api.IntegrationTests/Auth/AuthorizationSweepTests.cs` para esperar 11 rotas sob `/api/connections`, e acrescentar a `Operations/MigrationTests.cs` o teste de atualização (SC-005): aplicar até `AddDatabaseConnections`, inserir conta e conexão, subir a aplicação e conferir que permanecem
- [X] T032 [P] Atualizar `docs/installation.md` (área Estrutura, o que é lido, bloqueios, efeito de renomear, usuário somente leitura) e o status em `README.md`
- [X] T033 Executar `dotnet test QueryAI.slnx` e `cd web && npm test && npm run lint && npm run build`, corrigindo falhas e conferindo que não há comentários nos arquivos novos
- [X] T034 Executar `specs/003-schema-scope/quickstart.md` com a imagem final usando `deploy/samples/ecommerce`, e confirmar com `log_statement=all` no banco externo que só as instruções fixas são enviadas, dentro de transação somente leitura
- [X] T035 Fazer a revisão de segurança (consultas de catálogo, controle de acesso e escopo) e registrar o resultado em `specs/003-schema-scope/security-review.md`

---

## Dependencies & Execution Order

```text
Setup → Foundational → US1 → US2 ─┐
                          └→ US3 ─┴→ Polish
```

- T003 → T004 → T005 → T006 → T007; T004 → T008 → T009 → T010.
- T012 → T013; T015, T016 → T017 → T018 → T019.
- US2 e US3 dependem da US1. US3 não depende da US2 no código, mas os testes de preservação de
  bloqueios (T027) usam os `PUT` de T024.
- Arquivos compartilhados, sempre em sequência: `StructureService.cs`, `StructureEndpoints.cs`,
  `StructurePage.jsx`, `StructureObjectItem.jsx`, `structure.js` e `DependencyInjection.cs`.

## Parallel Opportunities

```text
US1:          T012 e T014; depois T015 e T016
US2 testes:   T020, T021 e T022
US3 testes:   T026, T027 e T028
Polish:       T031 e T032
```

## Implementation Strategy

**MVP**: T001–T019 (ver a estrutura). Valide com o banco de e-commerce, siga para US2 (necessária
antes de executar consultas), depois US3 e Polish.

**Pré-requisitos locais**: Docker, Node.js 24 e SDK .NET 10 (ou contêiner do SDK para compilar e
testar).
