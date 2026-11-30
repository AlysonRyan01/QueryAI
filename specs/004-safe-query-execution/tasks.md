# Tasks: Execução Segura de Consultas

**Input**: documentos em `specs/004-safe-query-execution/`: [plan.md](./plan.md),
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
- Endpoints chamam o serviço da Application; o serviço valida a própria entrada com
  `ValidateToErrorAsync` e devolve `Result`/`Result<T>`.
- I/O assíncrono com `CancellationToken`; `TreatWarningsAsErrors` ligado; mensagens em português.
- O texto do usuário nunca chega ao banco externo sem passar pelo validador e pela reescrita.
- Na dúvida, recusar: o que não estiver numa lista permitida é recusado.
- Dados de resultado e senhas nunca são gravados nem registrados em log.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode ser feita em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: US1, US2 ou US3

---

## Phase 1: Setup

- [X] T001 Adicionar `pgsqlparser` 2.1.0 (grupo Infrastructure) em `Directory.Packages.props` e em `src/QueryAI.Infrastructure/QueryAI.Infrastructure.csproj`, com `InternalsVisibleTo` para `QueryAI.Infrastructure.Tests`; criar o projeto `tests/QueryAI.Infrastructure.Tests/QueryAI.Infrastructure.Tests.csproj` no padrão de `tests/QueryAI.Domain.Tests` (xUnit v3, Shouldly, referência à Infrastructure) e incluí-lo em `QueryAI.slnx`
- [X] T002 Trocar a versão `0.3.0` por `0.4.0` em `Directory.Build.props`, `docker-compose.yml`, `src/QueryAI.Api/Dockerfile`, `web/Dockerfile`, `web/package.json` (com `npm version 0.4.0 --no-git-tag-version`) e `0.3.0-dev` por `0.4.0-dev` em `web/vite.config.js`

---

## Phase 2: Foundational (bloqueia as histórias)

- [X] T003 Criar `tests/QueryAI.Infrastructure.Tests/Parsing/ParserBehaviorTests.cs` comprovando research R1: a biblioteca nativa carrega; o percurso da árvore encontra `RangeVar`, `ColumnRef` e `FuncCall` dentro de subconsulta, CTE, `EXISTS`, junção, `UNION`, `CASE` e janela; a contagem de comandos; a troca de um `RangeVar` por subconsulta com geração do SQL que volta a ser analisado com o mesmo significado; nomes com aspas, espaços e acentos. A execução desta biblioteca foi barrada no planejamento: **pedir autorização ao usuário antes de executar** e, se algum teste falhar, parar e revisar R1
- [X] T004 [P] Criar em `src/QueryAI.Domain/Querying/` `Enums/ExecutionStatus.cs` (`Running`, `Succeeded`, `Rejected`, `Failed`, `TimedOut`, `Cancelled`, `CredentialsRejected`, `Unreachable`, `CredentialsUnreadable`), `Enums/RejectionCode.cs` (os 13 códigos de data-model.md em PascalCase) e `Errors/QueryingErrors.cs` (`NotSupported` = `querying_not_supported`, Conflict)
- [X] T005 Criar em `src/QueryAI.Domain/Querying/Models/` `ScopeObject.cs` (schema, nome, espécie, se está bloqueado, colunas), `ScopeColumn.cs` (nome, tipo, ordem, se está bloqueada), `ExecutionScope.cs` (criado a partir da conexão e dos objetos da estrutura; recusa `structure_never_read` e `structure_outdated`; localiza objeto por schema e nome exatos), `Rejection.cs` (código, mensagem em português, item), `ValidatedStatement.cs` (comando a executar e objetos referenciados), `ValidationResult.cs` (aceito ou recusa) e `ExecutionResult.cs` (situação, recusa, mensagem, colunas, linhas de texto anulável, cortado, duração)
- [X] T006 [P] Criar `tests/QueryAI.Domain.Tests/Querying/ExecutionScopeTests.cs`: nunca lida, desatualizada, bloqueios de objeto e de coluna (coluna de objeto bloqueado é bloqueada), ordem das colunas e busca exata por nome
- [X] T007 [P] Criar `src/QueryAI.Domain/Querying/Entities/QueryRecord.cs` e `tests/QueryAI.Domain.Tests/Querying/QueryRecordTests.cs` conforme data-model.md: `ConnectionName` "varchar(80)"; `Statement` "1 a 20.000 caracteres"; criado como `Running`; conclusão uma única vez; `RejectionCode` "só em `Rejected`"; `RowCount` "só em `Succeeded`"; `Truncated` "padrão `false`"; `DurationMs` "nulo enquanto `Running`"
- [X] T008 Criar `src/QueryAI.Application/Abstractions/Databases/Interfaces/ISqlValidator.cs` (`DatabaseKind Kind`, `Validate(string statement, ExecutionScope scope)`), `Abstractions/Databases/Interfaces/ISqlExecutor.cs` (`DatabaseKind Kind`, `ExecuteAsync(ConnectionAccess access, string password, ValidatedStatement statement, CancellationToken)`) e `Abstractions/Persistence/Interfaces/IQueryRecordRepository.cs` (`Add`)
- [X] T009 Criar `src/QueryAI.Infrastructure/Persistence/Configurations/QueryRecordConfiguration.cs` (tabela `query_records`, comprimentos de data-model.md, enums como string, sem chaves estrangeiras, índice em `created_at_utc`), o `DbSet` em `Persistence/Contexts/AppDbContext.cs`, `Persistence/Repositories/QueryRecordRepository.cs` e o registro em `src/QueryAI.Infrastructure/DependencyInjection.cs`
- [X] T010 Gerar a migration aditiva `AddQueryRecords` em `src/QueryAI.Infrastructure/Persistence/Migrations/` com o comando `dotnet ef` do `README.md`

**Checkpoint**: biblioteca comprovada, solução compila e os testes anteriores passam (exceto o de contrato).

---

## Phase 3: User Story 1 - Executar uma consulta de leitura e ver o resultado (Priority: P1) 🎯 MVP

**Goal**: executar um único `SELECT` validado e reescrito, com limites, e mostrar o resultado.

**Independent Test**: executar uma junção com agrupamento no banco de e-commerce; tentar um `DELETE`
e ver a recusa.

### Tests for User Story 1

- [X] T011 [P] [US1] Criar em `tests/QueryAI.Infrastructure.Tests/Validation/` `AcceptedStatementTests.cs` (junções, `WITH` inclusive recursivo, `UNION`/`INTERSECT`/`EXCEPT`, `VALUES`, subconsultas, janelas, funções e tipos permitidos) e `RejectedStatementTests.cs` (coleção de SC-001: DML, DDL, DCL, `COPY`, `CALL`, `DO`, `SET`, `EXPLAIN`, múltiplos comandos, `INTO`, `FOR UPDATE`/`SHARE`, parâmetros, CTE com escrita, função no `FROM`, `TABLESAMPLE`, funções perigosas como `pg_sleep`, `pg_read_file`, `dblink`, `set_config`, `nextval` e função de outro schema, operador e tipo de outro schema, tipos `reg*`, texto vazio, só comentários, sintaxe inválida, variações de caixa, comentários e codificação), cada um com o código de recusa esperado
- [X] T012 [P] [US1] Criar `tests/QueryAI.Infrastructure.Tests/Rewrite/ProjectionRewriteTests.cs`: cada tabela vira subconsulta com as colunas permitidas na ordem; apelido preservado ou igual ao nome; `ONLY` preservado; nomes de CTE intactos; aplicação em subconsultas, junções e conjuntos; aspas e acentos; o comando gerado é analisado novamente sem erro
- [X] T013 [US1] Criar em `tests/QueryAI.Application.Tests/Fakes/` `FakeSqlValidator.cs`, `FakeSqlExecutor.cs` e `InMemoryQueryRecordRepository.cs`, e `tests/QueryAI.Application.Tests/Querying/QueryServiceTests.cs`: registro `Running` gravado antes de executar e concluído depois; recusa não chega ao executor e é registrada; senha ilegível; `connection_not_found`; `querying_not_supported`; cancelamento conclui o registro como `Cancelled`; texto vazio ou acima de 20.000 é `validation_failed`
- [X] T014 [P] [US1] Criar `tests/QueryAI.Api.IntegrationTests/Querying/QueryExecutionTests.cs` com PostgreSQL real: colunas e linhas de junção e agrupamento, tipos como texto, nulo diferente de vazio, corte em 1.000 linhas e em 5 MB, célula encurtada em 10.000 caracteres, interrupção aos 30 s sem consulta ativa depois, mensagem do banco em `Failed`, credencial recusada e servidor inalcançável, comando executado devolvido, e nenhum dado de resultado ou senha em `query_records` e nos logs
- [X] T015 [P] [US1] Criar `web/src/pages/Query/QueryPage.test.jsx` com `renderApp`: executar por botão e Ctrl+Enter, desabilitado com campo vazio, resultado com quantidade, duração e aviso de corte, `NULL` esmaecido, sem linhas, comando executado recolhido, mensagem de cada `status`, texto preservado após falha e link "Consultar" só em conexões PostgreSQL

### Implementation for User Story 1

- [X] T016 [P] [US1] Criar em `src/QueryAI.Infrastructure/Databases/Policies/` `PostgreSqlAllowedNodes.cs`, `PostgreSqlAllowedFunctions.cs` e `PostgreSqlAllowedTypes.cs` (research R3)
- [X] T017 [US1] Criar `src/QueryAI.Infrastructure/Databases/Services/PostgreSqlProjectionRewriter.cs` conforme R2: troca cada tabela ou visão referenciada por subconsulta com as colunas permitidas e gera o SQL a partir da árvore
- [X] T018 [US1] Criar `src/QueryAI.Infrastructure/Databases/Services/PostgreSqlSqlValidator.cs`: exatamente um `SelectStmt`; todo nó percorrido precisa estar na lista; regras de R3 com código, mensagem em português e item; referências a tabelas exigem schema, salvo CTE visível, e precisam existir e estar liberadas no `ExecutionScope`; ao aceitar, devolver o comando reescrito por `PostgreSqlProjectionRewriter`; registrar como `ISqlValidator` em `src/QueryAI.Infrastructure/DependencyInjection.cs`
- [X] T019 [US1] Criar `src/QueryAI.Infrastructure/Databases/Services/PostgreSqlSqlExecutor.cs` (as métricas ficam em `src/QueryAI.Application/Querying/Services/QueryMetrics.cs`, pois as recusas acontecem antes dele): conexão por `PostgreSqlDataSourceFactory` (10 s); transação com as instruções fixas de R5, sempre desfeita; leitor com `AllResultTypesAreUnknown` e acesso sequencial; limites e cancelamento de R7; `57014` → `TimedOut`; categorias de conexão como no leitor de estrutura; em `Failed` devolver só a mensagem principal; métricas no `Meter` `QueryAI.Queries`; registrar como `ISqlExecutor`
- [X] T020 [P] [US1] Criar em `src/QueryAI.Application/Querying/` `Requests/ExecuteStatementRequest.cs`, `Validations/ExecuteStatementRequestValidator.cs` (`statement` "1 a 20.000 caracteres"), `Dtos/ExecutionResultDto.cs` e `Dtos/RejectionDto.cs` conforme `contracts/openapi.yaml`
- [X] T021 [US1] Criar `src/QueryAI.Application/Querying/Services/QueryService.cs` (R9: carrega conexão e estrutura, grava `Running`, valida, decifra só se aceito, executa com prazo de 45 s, conclui o registro com `CancellationToken.None`, log estruturado com conexão, usuário, comando, situação, duração e linhas) e registrar em `src/QueryAI.Application/DependencyInjection.cs`
- [X] T022 [US1] Criar `src/QueryAI.Api/Endpoints/QueryEndpoints.cs` (`POST /api/connections/{id:guid}/queries`, `RequireAuthorization`) e mapear em `src/QueryAI.Api/Program.cs`
- [X] T023 [US1] Criar `web/src/api/queries.js` (aceita `signal`), `web/src/pages/Query/QueryPage.jsx`, `ResultTable.jsx` e `executionMessages.js` (com `.module.css`) conforme `contracts/ui-routes.md`, a rota `/conexoes/:id/consulta` em `web/src/app/router.jsx` e o link "Consultar" em `web/src/pages/Connections/ConnectionsPage.jsx`

**Checkpoint**: execução e limites funcionam. **Não publicar antes de concluir a US2.**

---

## Phase 4: User Story 2 - Garantir que só o autorizado é consultado (Priority: P2)

**Goal**: recusar, com explicação, itens bloqueados ou fora da estrutura, estrutura desatualizada,
usuário com escrita e tabelas internas.

**Independent Test**: consultar uma coluna bloqueada de várias formas, usar um usuário
administrador e alterar o banco depois da leitura.

### Tests for User Story 2

- [X] T024 [P] [US2] Criar `tests/QueryAI.Infrastructure.Tests/Validation/ScopeRuleTests.cs`: coluna bloqueada no resultado, filtro, junção, agrupamento, ordenação, subconsulta e CTE; `*`, `apelido.*`, linha inteira, notação de atributo, `NATURAL JOIN` e `USING`; coluna homônima qualificada por outra tabela aceita; objeto bloqueado; fora da estrutura (inclusive `pg_catalog`, `information_schema` e partição); schema obrigatório; apelidos repetidos, lista de apelidos de colunas e referência de três partes
- [X] T025 [P] [US2] Criar `tests/QueryAI.Domain.Tests/Querying/StructureDriftTests.cs`: coluna adicionada, removida, renomeada, tipo ou espécie alterados e item que deixou de ser legível geram diferença; estrutura igual não gera
- [X] T026 [P] [US2] Criar `tests/QueryAI.Api.IntegrationTests/Querying/QueryScopeTests.cs`: nenhum resultado contém valores marcadores de colunas bloqueadas em todas as formas de T024 (SC-002); estrutura nunca lida e desatualizada; `structure_changed` após adicionar e renomear coluna; `user_can_write` para superusuário, `CREATEDB`, `CREATE` em schema, `INSERT` por tabela e `UPDATE` por coluna, e aceite do usuário somente leitura; `internal_table` com conexão ao banco interno usando usuário somente leitura
- [X] T027 [P] [US2] Criar `web/src/pages/Query/QueryRefusal.test.jsx`: mensagem e item de cada código, link para a estrutura nos casos de estrutura, orientação em `user_can_write` e texto preservado

### Implementation for User Story 2

- [X] T028 [US2] Acrescentar a `PostgreSqlSqlValidator.cs` as regras de R4 e as recusas de apelidos repetidos, lista de apelidos de colunas e referência de três partes (criar `PostgreSqlColumnRules.cs` na mesma pasta para as regras de coluna)
- [X] T029 [US2] Criar `src/QueryAI.Domain/Querying/Policies/StructureDrift.cs` (compara objetos referenciados do escopo com os observados no banco)
- [X] T030 [US2] Criar em `src/QueryAI.Infrastructure/Databases/Services/` `PostgreSqlReadOnlyUserCheck.cs`, `PostgreSqlStructureCheck.cs` e `PostgreSqlInternalTableCheck.cs` com as instruções fixas de R6 (nomes como parâmetros), chamadas por `PostgreSqlSqlExecutor.cs` na mesma transação, antes do comando, cada uma registrada em log
- [X] T031 [US2] Adicionar a `QueryPage.jsx` o componente `web/src/pages/Query/RejectionNotice.jsx` com as mensagens, o item e os links de `contracts/ui-routes.md`

**Checkpoint**: US1 e US2 completas formam o mínimo publicável (quickstart, seções 1 e 2).

---

## Phase 5: User Story 3 - Cancelar consultas e saber o que as visões expõem (Priority: P3)

**Goal**: cancelar uma execução e avisar sobre visões liberadas quando há bloqueios.

**Independent Test**: cancelar uma consulta lenta; bloquear uma coluna e ver o aviso.

### Tests for User Story 3

- [X] T032 [P] [US3] Criar `tests/QueryAI.Api.IntegrationTests/Querying/QueryCancellationTests.cs`: cancelar a requisição remove a consulta de `pg_stat_activity` em até 2 s e o registro fica `Cancelled`
- [X] T033 [P] [US3] Criar `web/src/pages/Query/QueryCancel.test.jsx` e `web/src/components/ViewWarning.test.jsx`: "Cancelar" só durante a execução, aborta a requisição, sair da tela cancela, nova execução possível; aviso com nomes das visões liberadas apenas quando há item bloqueado, nas duas telas

### Implementation for User Story 3

- [X] T034 [US3] Adicionar a `QueryPage.jsx` o botão "Cancelar" com `AbortController` e o cancelamento ao sair da tela
- [X] T035 [US3] Criar `web/src/components/ViewWarning.jsx` (com `.module.css`) e usá-lo em `web/src/pages/Query/QueryPage.jsx` e `web/src/pages/Structure/StructurePage.jsx`

**Checkpoint**: as três histórias funcionam (quickstart, seção 3).

---

## Phase 6: Polish

- [X] T036 [P] Atualizar `tests/QueryAI.Api.IntegrationTests/Auth/AuthorizationSweepTests.cs` para 12 rotas sob `/api/connections` e acrescentar a `Operations/MigrationTests.cs` a atualização a partir de `AddDatabaseStructure` preservando conta, conexão, estrutura e bloqueios (SC-007)
- [X] T037 [P] Atualizar `docs/installation.md` (tela de consulta, exigência de usuário somente leitura com exemplo de criação, limites, construções recusadas, aviso sobre visões, registro do texto das consultas) e o status em `README.md`
- [X] T038 Executar `dotnet test QueryAI.slnx` e `cd web && npm test && npm run lint && npm run build`, conferindo pacotes vulneráveis e a ausência de comentários nos arquivos novos
- [X] T039 Executar `specs/004-safe-query-execution/quickstart.md` com a imagem final em instância isolada: carregamento da biblioteca nativa, cancelamento através do proxy web (SC-003), resultado de 1.000 linhas em até 3 s (SC-005) e, com `log_statement=all` no banco externo, só as instruções fixas e o comando reescrito
- [X] T040 Fazer a revisão de segurança do validador, da reescrita, do acesso e das credenciais, registrar em `specs/004-safe-query-execution/security-review.md` e recomendar ao usuário uma revisão independente antes de publicar

---

## Dependencies & Execution Order

```text
Setup → Foundational → US1 → US2 → US3 → Polish
```

- T001 → T003; se T003 falhar, nada depois dela deve ser feito sem revisar o plano.
- T004 → T005 → T006/T008; T004 → T007 → T009 → T010.
- T016 → T017 → T018 → T019 → T021 → T022 → T023.
- US2 depende da US1; US3 depende da tela da US1 e, para o aviso, da estrutura da feature 003.
- Arquivos compartilhados, sempre em sequência: `PostgreSqlSqlValidator.cs`,
  `PostgreSqlSqlExecutor.cs`, `QueryPage.jsx` e `DependencyInjection.cs`.

## Parallel Opportunities

```text
Foundational: T006 e T007, depois de T004 e T005
US1 testes:   T011, T012, T014 e T015
US1 código:   T016 e T020
US2 testes:   T024, T025, T026 e T027
US3 testes:   T032 e T033
Polish:       T036 e T037
```

## Implementation Strategy

**MVP publicável**: T001–T031 (US1 e US2). A execução sem as proteções da US2 não atende à
constituição. Depois, US3 e Polish.

**Pré-requisitos locais**: Docker, Node.js 24 e SDK .NET 10 (ou contêiner do SDK).
