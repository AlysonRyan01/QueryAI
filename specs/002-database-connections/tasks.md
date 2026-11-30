# Tasks: Conexões com Bancos de Dados (MVP)

**Input**: documentos em `specs/002-database-connections/`: [plan.md](./plan.md),
[spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md),
[contracts/](./contracts/), [quickstart.md](./quickstart.md)

**Tests**: obrigatórios (constituição, Princípio V). Escreva os testes de cada história antes da
implementação e confirme que falham.

## Regras para todas as tarefas

- Nenhum comentário em código ou configuração (`CLAUDE.md`).
- Um tipo por arquivo, sem tipos aninhados, inclusive nos testes; namespace igual à pasta; nenhum
  arquivo solto na pasta do contexto (nomes de pasta: constituição, Princípio III).
- Nenhum tipo com nome terminado em `Query`, `Command`, `CommandHandler`, `QueryHandler` ou
  `Mediator`.
- Endpoints chamam os serviços da Application; cada serviço valida a própria entrada com
  `ValidateToErrorAsync` e devolve `Result`/`Result<T>`.
- I/O assíncrono com `CancellationToken`; `TreatWarningsAsErrors` ligado; mensagens em português.
- A senha de conexão nunca entra em resposta, mensagem de erro, log ou `record`.
- Nenhuma consulta é executada nos bancos externos.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode ser feita em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: US1 ou US2

---

## Phase 1: Setup

- [X] T001 Adicionar `Microsoft.Data.SqlClient` 7.1.2 (grupo Infrastructure) e `Testcontainers.MsSql` 4.17.0 (grupo Tests) em `Directory.Packages.props` e referenciá-los em `src/QueryAI.Infrastructure/QueryAI.Infrastructure.csproj` e `tests/QueryAI.Api.IntegrationTests/QueryAI.Api.IntegrationTests.csproj`
- [X] T002 Em `Directory.Build.props`, mudar `InvariantGlobalization` para `false` (research R3); trocar a versão `0.1.0` por `0.2.0` nesse arquivo, em `docker-compose.yml`, `src/QueryAI.Api/Dockerfile`, `web/Dockerfile`, `web/package.json` (atualizando o lock com `npm install --package-lock-only`) e `0.1.0-dev` por `0.2.0-dev` em `web/vite.config.js`
- [X] T003 Adicionar `QUERYAI_ENCRYPTION_KEY=change-me` a `.env.example` e `QUERYAI_ENCRYPTION_KEY: ${QUERYAI_ENCRYPTION_KEY:?Defina QUERYAI_ENCRYPTION_KEY no arquivo .env}` ao serviço `api` em `docker-compose.yml`, sem valor padrão

---

## Phase 2: Foundational (bloqueia as histórias)

- [X] T004 [P] Criar `DatabaseKind.cs` (`PostgreSql`, `SqlServer`) e `ConnectionTestStatus.cs` (`Succeeded`, `CredentialsRejected`, `Unreachable`, `CredentialsUnreadable`, `Failed`) em `src/QueryAI.Domain/Connections/Enums/`, `ConnectionErrors.cs` em `src/QueryAI.Domain/Connections/Errors/` com `NotFound` (`connection_not_found`) e `NameTaken` (`connection_name_taken`, Conflict), e os valores `ConnectionCreated`, `ConnectionUpdated`, `ConnectionRemoved` em `src/QueryAI.Domain/Auditing/Enums/SecurityEventType.cs`
- [X] T005 Criar `src/QueryAI.Domain/Connections/Models/ConnectionAccess.cs` (record sem senha: `Kind`, `Host`, `Port`, `Database`, `Username`, `UseEncryption`) e `src/QueryAI.Domain/Connections/Entities/DatabaseConnection.cs` (herda `Entity`) com `Name` ("obrigatório, 2 a 80 após remover espaços das pontas"), `NormalizedName` (maiúsculas), `Description` (até 500, opcional), `Kind`, `Host` (até 253, "letras, dígitos, `.` `-` `_` `:`; não começa por `-`"), `Port` (1 a 65535), `DatabaseName` e `Username` (até 128, obrigatórios), `PasswordCiphertext`, `UseEncryption`, `CreatedAtUtc`, `UpdatedAtUtc`, propriedade `Access`, `NormalizeName` estático, `Create(name, description, access, now)` e `SetPassword(ciphertext)`
- [X] T006 [P] Criar `tests/QueryAI.Domain.Tests/Connections/DatabaseConnectionCreateTests.cs`: normalização e limites do nome, hosts inválidos (`/var/run`, `a,b`, `srv\inst`, com espaço, começando por `-`) e válidos (IPv4, IPv6, `sql_server`) e porta fora de 1–65535
- [X] T007 [P] Criar as interfaces `src/QueryAI.Application/Abstractions/Security/Interfaces/ICredentialProtector.cs` (`byte[] Protect(string password, Guid connectionId)`, `bool TryUnprotect(byte[] ciphertext, Guid connectionId, out string password)`), `src/QueryAI.Application/Abstractions/Databases/Interfaces/IDatabaseProvider.cs` (`DatabaseKind Kind`, `Task<ConnectionTestStatus> TestAsync(ConnectionAccess access, string password, CancellationToken cancellationToken)`) e `src/QueryAI.Application/Abstractions/Persistence/Interfaces/IDatabaseConnectionRepository.cs` (`GetByIdAsync`, `ListAsync` por `NormalizedName`, `NameExistsAsync(normalizedName, exceptId)`, `Add`, `Remove`)
- [X] T008 Criar `src/QueryAI.Infrastructure/Persistence/Configurations/DatabaseConnectionConfiguration.cs` (tabela `database_connections`, comprimentos de data-model.md, `kind` como string varchar(20), `password_ciphertext` obrigatório, índice único em `normalized_name`), o `DbSet` em `Persistence/Contexts/AppDbContext.cs`, `Persistence/Repositories/DatabaseConnectionRepository.cs` e o registro em `src/QueryAI.Infrastructure/DependencyInjection.cs`
- [X] T009 Gerar a migration aditiva `AddDatabaseConnections` em `src/QueryAI.Infrastructure/Persistence/Migrations/` com o comando `dotnet ef` do `README.md` e conferir que não altera tabelas existentes
- [X] T010 Criar `src/QueryAI.Infrastructure/Security/Settings/CredentialEncryptionSettings.cs` (`Key` em Base64) e `src/QueryAI.Infrastructure/Security/Services/CredentialProtector.cs` (AES-256-GCM; guardado = byte de versão `1` + nonce aleatório de 12 bytes + tag de 16 bytes + texto cifrado; `connectionId` como dado autenticado adicional; `TryUnprotect` devolve `false` para formato ou tag inválidos) e registrar como singleton em `src/QueryAI.Infrastructure/DependencyInjection.cs`
- [X] T011 Preencher a configuração a partir de `QUERYAI_ENCRYPTION_KEY` com `ValidateOnStart()` em `src/QueryAI.Api/Setup/OptionsRegistration.cs` e criar `src/QueryAI.Api/Validations/CredentialEncryptionSettingsValidator.cs`: falha citando a variável se ausente ou valor de exemplo (`OptionsValidation.Require`), Base64 inválido ou tamanho diferente de 32 bytes
- [X] T012 Pôr uma chave de teste nas configurações padrão de `tests/QueryAI.Api.IntegrationTests/Infrastructure/QueryAIWebApplicationFactory.cs`, acrescentar a `Operations/ConfigurationValidationTests.cs` os casos vazia, `change-me`, `abc` e 16 bytes, e criar `Connections/CredentialProtectorTests.cs` (ida e volta, nonces diferentes, outro `connectionId`, byte alterado e outra chave falham)
- [X] T013 [P] Criar em `tests/QueryAI.Api.IntegrationTests/Infrastructure/` `ExternalPostgresDatabase.cs` (banco e usuário somente leitura no `PostgresFixture`), `SqlServerFixture.cs` (assembly fixture que sobe `mcr.microsoft.com/mssql/server:2022-latest` no primeiro uso, ou usa `QUERYAI_TEST_SQLSERVER`) e `ExternalSqlServerDatabase.cs`

**Checkpoint**: solução compila, migration aplica e os testes passam.

---

## Phase 3: User Story 1 - Cadastrar, testar e listar conexões (Priority: P1) 🎯 MVP

**Goal**: cadastrar, testar, salvar e listar conexões PostgreSQL e SQL Server.

**Independent Test**: cadastrar uma conexão, testar com sucesso, salvar e vê-la listada; testar com
senha errada e ver a mensagem de falha.

### Tests for User Story 1

- [X] T014 [US1] Criar em `tests/QueryAI.Application.Tests/Fakes/` `InMemoryDatabaseConnectionRepository.cs`, `FakeCredentialProtector.cs` e `FakeDatabaseProvider.cs`
- [X] T015 [US1] Criar `tests/QueryAI.Application.Tests/Connections/ConnectionServiceCreateTests.cs` (cifra a senha; audita `ConnectionCreated` com `connectionId` e `connectionName`; nome repetido ou `DuplicateKeyException` viram `connection_name_taken`; limites geram `validation_failed` sem ecoar a senha) e `ConnectionTestServiceTests.cs` (rascunho exige senha; teste salvo decifra; ilegível devolve `CredentialsUnreadable` sem chamar o provedor; inexistente vira `connection_not_found`; prazo estourado vira `Unreachable`)
- [X] T016 [P] [US1] Criar `tests/QueryAI.Api.IntegrationTests/Connections/ConnectionCreateTests.cs` (201 sem senha, lista ordenada, 409, 400, banco interno aceito, texto puro ausente da tabela, auditoria) e `ConnectionSecretLeakTests.cs` (senhas marcadoras em sucesso, falha, criação, requisição inválida e listagem não aparecem em `Factory.Logs.AllText` nem em respostas)
- [X] T017 [P] [US1] Criar `tests/QueryAI.Api.IntegrationTests/Connections/PostgreSqlConnectionTestTests.cs`: `Succeeded`; `CredentialsRejected`; `Unreachable` para nome inexistente e para `10.255.255.1` em até 15 s; `Failed` para banco inexistente e para criptografia ligada contra servidor sem SSL; teste da conexão salva
- [X] T018 [P] [US1] Criar `tests/QueryAI.Api.IntegrationTests/Connections/SqlServerConnectionTestTests.cs`: `Succeeded` com e sem criptografia, `CredentialsRejected`, `Failed` para banco inexistente e `Unreachable` em até 15 s
- [X] T019 [P] [US1] Criar `web/src/pages/Connections/ConnectionsPage.test.jsx` e `ConnectionFormPage.test.jsx` com `renderApp`: estado vazio, lista, testar pela lista, porta sugerida sem sobrescrever a alterada, criptografia marcada, mensagem de cada `status`, salvar sem testar, nome repetido e erros por campo

### Implementation for User Story 1

- [X] T020 [P] [US1] Criar em `src/QueryAI.Application/Connections/` as classes `Requests/ConnectionAccessRequest.cs` (`kind`, `host`, `port`, `database`, `username`, `password`, `useEncryption`) e `Requests/SaveConnectionRequest.cs` (os mesmos mais `name` e `description`), e em `Validations/` `ConnectionAccessRequestValidator.cs`, `SaveConnectionRequestValidator.cs` e `ConnectionValidationRules.cs`: `name` 2 a 80; `description` até 500; `kind` válido; `host` 1 a 253 entre letras, dígitos, `.` `-` `_` `:` sem começar por `-`; `port` 1 a 65535; `database` e `username` 1 a 128; `password` obrigatória, 1 a 1024, sem remover espaços
- [X] T021 [P] [US1] Criar `ConnectionDto.cs` e `ConnectionTestResultDto.cs` em `src/QueryAI.Application/Connections/Dtos/` conforme `contracts/openapi.yaml`
- [X] T022 [US1] Criar `src/QueryAI.Application/Connections/Services/ConnectionService.cs` com `ListAsync` e `CreateAsync` (nome único; cifra com o id da entidade; trata `DuplicateKeyException`; audita com `ICurrentUser.UserId`) e registrar em `src/QueryAI.Application/DependencyInjection.cs`
- [X] T023 [US1] Criar `src/QueryAI.Application/Connections/Services/ConnectionTestService.cs` com `TestDraftAsync` e `TestSavedAsync(id)`; prazo total de 14 s com `CancellationTokenSource` ligado ao da requisição mais `WaitAsync` (estouro = `Unreachable`); registrar o resultado em log estruturado sem credenciais; registrar em `DependencyInjection.cs`
- [X] T024 [P] [US1] Criar `src/QueryAI.Infrastructure/Databases/Services/PostgreSqlDatabaseProvider.cs`: só abre e fecha; `NpgsqlDataSource` descartado a cada teste; carregamento de tipos desligado (`ConfigureTypeLoading`), `Pooling=false`, `Timeout=10`, `GssEncryptionMode.Disable`, `SslMode.Require` ou `Disable`, `IncludeErrorDetail=false`; categorias de research R8; logar só tipo e código das exceções
- [X] T025 [P] [US1] Criar `src/QueryAI.Infrastructure/Databases/Services/SqlServerDatabaseProvider.cs`: só abre e fecha; `DataSource="tcp:{host},{port}"`, `Encrypt=Mandatory` ou `Optional`, `TrustServerCertificate=true`, `Pooling=false`, `ConnectRetryCount=0`, `ConnectTimeout=10`, `PersistSecurityInfo=false`; categorias de research R8; logar só tipo e código
- [X] T026 [US1] Registrar os provedores em `src/QueryAI.Infrastructure/DependencyInjection.cs`, criar `src/QueryAI.Api/Endpoints/ConnectionEndpoints.cs` (grupo `/api/connections`, `RequireAuthorization`) com `GET /`, `POST /` (201), `POST /test` e `POST /{id:guid}/test`, e mapear em `src/QueryAI.Api/Program.cs`
- [X] T027 [P] [US1] Criar `web/src/api/connections.js` (list, create, testDraft, testSaved) e `Select.jsx`, `Checkbox.jsx`, `TextArea.jsx` com seus `.module.css` em `web/src/components/`, no padrão de `Input.jsx`
- [X] T028 [US1] Criar `web/src/pages/Connections/ConnectionFormPage.jsx`, `TestResult.jsx` e `testMessages.js` (com `.module.css`) conforme `contracts/ui-routes.md`
- [X] T029 [US1] Reescrever `web/src/pages/Connections/ConnectionsPage.jsx` (com `.module.css`) com lista, ação "Testar", "Nova conexão", estado vazio, carregamento e erro, utilizável a partir de 360 px, e adicionar a rota `/conexoes/nova` em `web/src/app/router.jsx`

**Checkpoint**: US1 funciona sozinha (quickstart, seções 1 e 2).

---

## Phase 4: User Story 2 - Editar e remover conexões (Priority: P2)

**Goal**: editar (sempre informando a senha) e remover conexões.

**Independent Test**: editar o endereço informando a senha, testar de novo, remover e confirmar que
some da lista.

### Tests for User Story 2

- [X] T030 [P] [US2] Criar `tests/QueryAI.Application.Tests/Connections/ConnectionServiceMaintenanceTests.cs`: senha obrigatória na edição e substituída; nome repetido; inexistente vira `connection_not_found`; auditoria `ConnectionUpdated` e `ConnectionRemoved`
- [X] T031 [P] [US2] Criar `tests/QueryAI.Api.IntegrationTests/Connections/ConnectionMaintenanceTests.cs`: `GET /{id}`, `PUT`, `DELETE` 204, 404 após remover, 400 sem senha, conexão ilegível após troca de chave volta a funcionar ao editar, senha ausente de respostas e logs
- [X] T032 [P] [US2] Criar `web/src/pages/Connections/ConnectionEditPage.test.jsx`: campos preenchidos, senha vazia e obrigatória, confirmação de remoção e aviso de conexão inexistente

### Implementation for User Story 2

- [X] T033 [US2] Adicionar `Update(name, description, access, now)` a `src/QueryAI.Domain/Connections/Entities/DatabaseConnection.cs` e `GetAsync`, `UpdateAsync`, `DeleteAsync` a `src/QueryAI.Application/Connections/Services/ConnectionService.cs`, com auditoria na mesma gravação
- [X] T034 [US2] Adicionar `GET /{id:guid}`, `PUT /{id:guid}` e `DELETE /{id:guid}` a `src/QueryAI.Api/Endpoints/ConnectionEndpoints.cs`
- [X] T035 [US2] Acrescentar `get`, `update` e `remove` a `web/src/api/connections.js`, estender `ConnectionFormPage.jsx` ao modo edição (rota `/conexoes/:id/editar` em `web/src/app/router.jsx`), criar `web/src/pages/Connections/DeleteConnectionModal.jsx` com `components/Modal.jsx` e adicionar as ações editar e remover em `ConnectionsPage.jsx`

**Checkpoint**: US1 e US2 funcionam (quickstart, seção 3).

---

## Phase 5: Polish

- [X] T036 [P] Fazer `tests/QueryAI.Api.IntegrationTests/Operations/OpenApiContractTests.cs` verificar todos os `specs/*/contracts/openapi.yaml` e confirmar que `Auth/AuthorizationSweepTests.cs` cobre as rotas de conexões com 401 anônimo (SC-004)
- [X] T037 [P] Atualizar `docs/installation.md` (chave: geração, backup, troca e passo obrigatório antes de atualizar; acesso de rede; usuário somente leitura; certificado não verificado), `README.md` (SQL Server nos testes e `QUERYAI_TEST_SQLSERVER`) e as linhas de `QUERYAI_ENCRYPTION_KEY` e `/conexoes` nos contratos de `specs/001-project-foundation/contracts/`
- [X] T038 Executar `dotnet test QueryAI.slnx` e `cd web && npm test && npm run lint && npm run build`, corrigindo falhas e conferindo que não há comentários nos arquivos novos
- [X] T039 Executar `specs/002-database-connections/quickstart.md` com a imagem final, incluindo a atualização a partir da versão anterior (SC-005)
- [X] T040 Fazer a revisão de segurança com `/security-review` e registrar o resultado e os riscos aceitos em `specs/002-database-connections/security-review.md`

---

## Dependencies & Execution Order

```text
Setup → Foundational → US1 → US2 → Polish
```

- T004 → T005 → T008 → T009.
- T007 → T010 → T011 → T012.
- T014 → T015. T020 → T022/T023 → T026. T024 e T025 antes de T026. T027 → T028 → T029.
- Arquivos compartilhados, sempre em sequência: `ConnectionService.cs`, `ConnectionEndpoints.cs`,
  `DependencyInjection.cs`, `router.jsx`, `connections.js` e `ConnectionsPage.jsx`.

## Parallel Opportunities

```text
US1 testes:  T016, T017, T018 e T019
US1 código:  T020, T021, T024, T025 e T027
US2 testes:  T030, T031 e T032
Polish:      T036 e T037
```

## Implementation Strategy

**MVP**: T001–T029 (cadastrar, testar e listar). Valide com o quickstart e siga para US2 e Polish.

**Pré-requisitos locais**: SDK .NET 10, Node.js 24 e Docker em máquina amd64.
