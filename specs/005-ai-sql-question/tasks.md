# Tasks: Pergunta em Linguagem Natural

**Input**: documentos em `specs/005-ai-sql-question/`: [plan.md](./plan.md), [spec.md](./spec.md),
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
- O SQL da IA só chega ao banco pela operação de consulta existente.
- À IA vão somente a pergunta, as instruções e nomes, tipos e espécie de itens liberados.
- A chave do provedor nunca aparece em respostas, erros, logs, registros, testes ou na conversa.
  Resultados e o texto da pergunta não vão para logs.
- Nenhum teste automatizado chama o provedor real.
- Testes em contêiner trabalham sobre uma cópia do projeto sem nenhum arquivo `.env`.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode ser feita em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: US1, US2 ou US3

---

## Phase 1: Setup

- [X] T001 Trocar a versão `0.4.0` por `0.5.0` em `Directory.Build.props`, `docker-compose.yml`, `src/QueryAI.Api/Dockerfile`, `web/Dockerfile`, `web/package.json` (com `npm version 0.5.0 --no-git-tag-version`) e `0.4.0-dev` por `0.5.0-dev` em `web/vite.config.js`
- [X] T002 Confirmar os quatro pontos de research R9 com chamadas reais. **Pedir autorização antes de executar**; o próprio usuário grava `QUERYAI_OPENROUTER_API_KEY` no `.env`. Usar um script temporário fora do repositório que leia a chave sem imprimi-la, envie somente nomes de tabelas inventados e mostre apenas o formato das respostas, no máximo 10 chamadas em um modelo barato. Registrar o resultado em `specs/005-ai-sql-question/research.md` e ajustar `contracts/openrouter.md`; se um ponto falhar, parar e revisar o plano. Sem chave disponível, perguntar se a implementação segue com o formato assumido e deixar a tarefa aberta

---

## Phase 2: Foundational (bloqueia as histórias)

- [X] T003 [P] Criar em `src/QueryAI.Domain/Questions/` `Enums/QuestionStatus.cs` (`Running`, `Answered`, `Unanswerable`, `Refused`, `LimitReached`, `ProviderFailed`, `InvalidResponse`, `TimedOut`, `Cancelled`), `Enums/QuestionFailureCode.cs` (os 18 códigos de data-model.md em PascalCase) e `Errors/QuestionErrors.cs` (mensagem em português por código, com o que fazer)
- [X] T004 [P] Criar `tests/QueryAI.Domain.Tests/Questions/QuestionRecordTests.cs` e `tests/QueryAI.Domain.Tests/AiModels/AiModelTests.cs` com as regras de data-model.md
- [X] T005 Criar `src/QueryAI.Domain/Questions/Entities/QuestionRecord.cs`: `ConnectionName` "varchar(80)"; `Question` "1 a 2.000 caracteres; caractere nulo vira `U+FFFD`"; `ModelId` "nulo quando recusada antes de haver modelo"; recusa direta como `Refused` ou `LimitReached`; início como `Running` concluído uma única vez; de `Running` para `Refused` só com `structure_too_large`, mantendo o consumo; `FailureCode` "só em `Refused`, `LimitReached`, `ProviderFailed` e `InvalidResponse`"; `Sql` "só em `Answered`, até 20.000 caracteres"; `Explanation` "só em `Unanswerable`, até 2.000 caracteres" (cortada no limite); tokens, custo e rodadas "padrão 0"; `DurationMs` "nulo enquanto `Running`"
- [X] T006 [P] Criar `src/QueryAI.Domain/AiModels/Entities/AiModel.cs` (`ModelId` "obrigatório, único; formato `provedor/modelo`", `Name`, ambos até 200; `StructuredOutput`; `IsDefault`; `CreatedAtUtc`) e `Errors/AiModelErrors.cs` (`ai_not_configured`, `model_already_listed`, `model_limit_reached`, `model_not_found`, `model_not_compatible`, `model_entry_not_found`, `ai_catalog_unavailable`)
- [X] T007 [P] Acrescentar `Unprocessable` (422) e `BadGateway` (502) em `src/QueryAI.Domain/Common/Enums/ErrorKind.cs`, as fábricas em `Common/Errors/Error.cs` e o mapeamento em `src/QueryAI.Api/Extensions/ResultExtensions.cs`
- [X] T008 Estender `src/QueryAI.Domain/Querying/Entities/QueryRecord.cs` com `QuestionId` "uuid null, sem chave estrangeira" (parâmetro opcional de `Start`), com teste em `tests/QueryAI.Domain.Tests/Querying/QueryRecordTests.cs`
- [X] T009 Criar as abstrações em `src/QueryAI.Application/Abstractions/`: `Ai/Interfaces/IAiChatClient.cs` (`IsConfigured`, `CompleteAsync`), `Ai/Interfaces/IAiModelCatalog.cs` (`ListAsync`, com os recursos de cada modelo); em `Ai/Models/` `AiChatRequest`, `AiMessage`, `AiToolDefinition`, `AiToolCall`, `AiResponseSchema`, `AiCompletion`, `AiUsage`, `AiCatalogModel`; `Ai/Enums/AiMessageRole.cs`; `Ai/Exceptions/AiProviderException.cs` (código de falha, espera sugerida e consumo conhecido) e `AiCatalogUnavailableException.cs`; `Databases/Interfaces/ISqlPromptRules.cs`; `Persistence/Interfaces/IAiModelRepository.cs` e `IQuestionRecordRepository.cs` (incluir, buscar por id, contar iniciadas desde um instante, primeira iniciada na janela, somar uso)
- [X] T010 Criar em `src/QueryAI.Infrastructure/Persistence/` `Configurations/AiModelConfiguration.cs` (índice único em `model_id` e índice único parcial em `is_default`) e `QuestionRecordConfiguration.cs` (colunas de data-model.md, enums como texto, `cost` "numeric(20,10)", índice em `created_at_utc`), a coluna `question_id` em `QueryRecordConfiguration.cs`, os `DbSet` em `Contexts/AppDbContext.cs`, os repositórios e o registro em `DependencyInjection.cs`
- [X] T011 Gerar a migration aditiva `AddAiQuestions` em `src/QueryAI.Infrastructure/Persistence/Migrations/` com o comando `dotnet ef` do `README.md`
- [X] T012 [P] Criar `src/QueryAI.Infrastructure/Ai/Settings/OpenRouterSettings.cs` e `src/QueryAI.Application/Questions/Settings/QuestionLimitSettings.cs` com os padrões de data-model.md; ligá-los às variáveis em `src/QueryAI.Api/Setup/OptionsRegistration.cs`; validar em `src/QueryAI.Api/Validations/` (chave opcional; coleta de dados "`false`" por padrão; endereço "HTTPS, salvo com HTTP inseguro permitido"; "maior que zero"; contexto "1.000 a 500.000"; saída "256 a 100.000"; rodadas "1 a 10") com testes em `tests/QueryAI.Api.IntegrationTests/Operations/`

**Checkpoint**: solução compila, migration aplicada e testes anteriores passam.

---

## Phase 3: User Story 1 - Perguntar em português e ver o resultado (Priority: P1) 🎯 MVP

**Goal**: da pergunta ao resultado, enviando só a estrutura liberada e executando pelo caminho atual.

**Independent Test**: com um modelo gravado no banco e o provedor substituído, perguntar, conferir o
SQL, o resultado e tudo o que foi enviado.

### Tests for User Story 1

- [X] T013 [P] [US1] Criar `tests/QueryAI.Infrastructure.Tests/Ai/OpenRouterChatClientTests.cs` (com `FakeHttpMessageHandler` em arquivo próprio): corpo conforme `contracts/openrouter.md` (`stream`, `max_completion_tokens`, `provider.data_collection` "deny", e "allow" só com a configuração, `require_parameters`, sem `response_format` quando o pedido não traz esquema), cabeçalhos sem `HTTP-Referer`, título ou `user`; blocos de streaming com comentários, conteúdo e chamada de ferramenta em fragmentos; `usage` no último bloco; cada linha da tabela de erros de research R4 (inclusive os dois casos de 404), erro com HTTP 200, `finish_reason` `length` e `error`, resposta acima de 100.000 caracteres, fluxo cortado sem `[DONE]`, sem redirecionamento, sem nova tentativa e cancelamento que aborta a leitura
- [X] T014 [P] [US1] Criar `tests/QueryAI.Application.Tests/Questions/SqlGenerationServiceTests.cs` (com `Fakes/FakeAiChatClient.cs` e `FakeSqlPromptRules.cs`): primeira rodada obriga a ferramenta; lista só com liberados; colunas bloqueadas ausentes; nomes indisponíveis sem distinção; até 20 nomes; várias rodadas e o máximo; nenhuma tabela descrita vira `Unanswerable` sem a fase 2; fase 2 sem ferramentas, com o esquema quando o modelo o oferece e sem ele quando não; bloco de código aceito só nesse caso; `structure_too_large` na lista e nas descrições; respostas fora do formato (texto, JSON em bloco de código com saída estruturada, campos extras, `sql` vazio ou longo, ferramenta desconhecida, argumentos inválidos, sem ferramenta na primeira rodada); nome de tabela com instruções vai como valor JSON; consumo somado, inclusive em falha
- [X] T015 [P] [US1] Criar `tests/QueryAI.Application.Tests/Questions/QuestionServiceTests.cs` (com repositórios em memória em `Fakes/`): entrada vazia ou acima de 2.000, conexão inexistente ou SQL Server (`querying_not_supported`), `not_configured`, `no_model`, `model_not_listed`, estrutura nunca lida, desatualizada e `nothing_released`, todos sem chamar a IA e registrados; registro `Running` salvo antes da chamada; prazo de 60 s vira `TimedOut`; cancelamento grava `Cancelled`; falha inesperada conclui o registro; log sem o texto da pergunta
- [X] T016 [P] [US1] Estender `tests/QueryAI.Application.Tests/Querying/QueryServiceTests.cs`: ligação gravada só quando a pergunta é da mesma conexão, está `Answered` e o texto é igual ao SQL; nos outros casos a execução segue sem ligação
- [X] T017 [P] [US1] Criar em `tests/QueryAI.Api.IntegrationTests/` `Infrastructure/FakeOpenRouterHandler.cs` (substitui apenas o transporte do cliente `openrouter` e guarda cada pedido) e `Questions/QuestionTestBase.cs`, `Questions/QuestionFlowTests.cs` (pergunta, execução do SQL com `questionId`, dois registros ligados, sem chave, sem sessão) e `Questions/QuestionPrivacyTests.cs` (nos corpos enviados: nenhum dado de tabela, item bloqueado, endereço, porta, banco, usuário, senha ou mensagem do banco, SC-001; chave ausente de respostas, registros e logs)
- [X] T018 [P] [US1] Criar `tests/QueryAI.Api.IntegrationTests/Questions/MaliciousAnswerTests.cs` com SQL de escrita, vários comandos, coluna bloqueada, catálogos, função proibida e instruções em nomes: toda resposta passa pelas mesmas recusas e nada muda no banco (SC-002)
- [X] T019 [P] [US1] Criar `web/src/pages/Query/QuestionPanel.test.jsx`: aviso de envio, aviso de coleta quando permitida, estados, SQL preenchido e executado com `questionId`, recusa mostrada com o SQL, sem resposta com explicação em texto simples, mensagem por código com link, sem chave e sem modelo, cancelar nas duas fases sem executar depois, sair da tela e 2.000 caracteres

### Implementation for User Story 1

- [X] T020 [US1] Criar `src/QueryAI.Infrastructure/Ai/Services/OpenRouterStreamReader.cs`, `OpenRouterChatClient.cs` e os tipos de transporte em `Ai/Models/`; registrar o cliente HTTP `openrouter` em `DependencyInjection.cs` sem redirecionamento automático e sem os logs padrão, seguindo research R1, R4 e R5
- [X] T021 [P] [US1] Criar `src/QueryAI.Infrastructure/Databases/Services/PostgreSqlPromptRules.cs` com as regras do dialeto de `contracts/openrouter.md`, testar em `tests/QueryAI.Infrastructure.Tests/Ai/PostgreSqlPromptRulesTests.cs` e registrar
- [X] T022 [US1] Criar em `src/QueryAI.Application/Questions/` `Policies/QuestionInstructions.cs`, `Policies/DescribeTablesTool.cs`, `Policies/SqlAnswerSchema.cs`, os tipos em `Models/` e `Services/SqlGenerationService.cs` conforme research R2 e R3 e `contracts/openrouter.md`, usando `ExecutionScope`
- [X] T023 [US1] Criar em `src/QueryAI.Application/Questions/` `Requests/AskQuestionRequest.cs`, `Validations/AskQuestionRequestValidator.cs`, `Dtos/QuestionResultDto.cs`, `Services/QuestionMetrics.cs` (`Meter` `QueryAI.Ai`) e `Services/QuestionService.cs` (verificações antes da chamada, registro antes e depois, prazo de 60 s, cancelamento, log com ids, modelo, desfecho, consumo, duração e SQL); registrar em `DependencyInjection.cs`
- [X] T024 [US1] Alterar `src/QueryAI.Application/Querying/Requests/ExecuteStatementRequest.cs` (`Guid? QuestionId`) e `Services/QueryService.cs` para gravar a ligação conforme research R6
- [X] T025 [US1] Criar `src/QueryAI.Application/AiModels/Dtos/AiSettingsDto.cs`, `AiModelDto.cs` e `Services/AiModelService.cs` com a consulta da situação, lista e limites; criar `src/QueryAI.Api/Endpoints/QuestionEndpoints.cs` (POST `/api/connections/{id}/questions`) e `AiEndpoints.cs` (GET `/api/ai`), exigindo a conta, e mapear em `Program.cs`
- [X] T026 [US1] Criar `web/src/api/ai.js` e `questions.js`, aceitar `questionId` em `web/src/api/queries.js`, criar `web/src/pages/Query/QuestionPanel.jsx` e `questionMessages.js` e integrar em `QueryPage.jsx` conforme `contracts/ui-routes.md`, sem quebrar os testes existentes da tela

**Checkpoint**: US1 verificável com o provedor substituído. **Não publicar sem US2 e US3.**

---

## Phase 4: User Story 2 - Escolher os modelos de IA (Priority: P2)

**Goal**: montar a lista de modelos pela interface, com padrão e validação.

**Independent Test**: adicionar dois modelos, definir o padrão e perguntar com cada um.

### Tests for User Story 2

- [X] T027 [P] [US2] Criar `tests/QueryAI.Infrastructure.Tests/Ai/OpenRouterModelCatalogTests.cs`: compatível só com `tools` e `tool_choice`, marcando `structured_outputs`; preço por token convertido para milhão e ausente quando inválido; cache de 1 hora; falha e resposta inesperada viram `AiCatalogUnavailableException`
- [X] T028 [P] [US2] Criar `tests/QueryAI.Application.Tests/AiModels/AiModelServiceTests.cs`: sem chave, busca por nome ou identificador com no máximo 50, inexistente, incompatível, repetido, "No máximo 20 linhas", "o primeiro adicionado vira padrão; ao removê-lo, o mais antigo assume", troca de padrão e item inexistente
- [X] T029 [P] [US2] Criar `tests/QueryAI.Api.IntegrationTests/AiModels/AiModelEndpointTests.cs`: operações e códigos de `contracts/openapi.yaml`, exigência da conta e do header CSRF, padrão único com requisições simultâneas e uso do novo padrão sem reiniciar
- [X] T030 [P] [US2] Criar `web/src/pages/Settings/AiSettings.test.jsx` (inclusive aviso de coleta e "sem formato garantido") e ampliar `web/src/pages/Query/QuestionPanel.test.jsx` com o seletor de modelo

### Implementation for User Story 2

- [X] T031 [US2] Criar `src/QueryAI.Infrastructure/Ai/Services/OpenRouterModelCatalog.cs` e registrar, com cache em memória
- [X] T032 [US2] Completar `src/QueryAI.Application/AiModels/` com `Requests/AddAiModelRequest.cs`, `Validations/AddAiModelRequestValidator.cs`, `Dtos/CatalogModelDto.cs` e as operações em `Services/AiModelService.cs`; acrescentar as rotas em `src/QueryAI.Api/Endpoints/AiEndpoints.cs`
- [X] T033 [US2] Criar `web/src/pages/Settings/AiSettings.jsx` com estilos, incluir em `SettingsPage.jsx`, completar `web/src/api/ai.js` e o seletor de modelo em `web/src/pages/Query/QuestionPanel.jsx`

**Checkpoint**: modelos geridos pela tela e usados nas perguntas.

---

## Phase 5: User Story 3 - Acompanhar e limitar o uso da IA (Priority: P3)

**Goal**: limites antes de cada chamada e consumo visível.

**Independent Test**: limite diário 2, três perguntas, conferir recusa e totais.

### Tests for User Story 3

- [X] T034 [P] [US3] Criar `tests/QueryAI.Application.Tests/Questions/QuestionLimitTests.cs`: "60 s deslizantes e dia do calendário em UTC", horário de liberação, recusas anteriores à chamada fora da contagem, registro `LimitReached` e IA não chamada
- [X] T035 [P] [US3] Criar `tests/QueryAI.Api.IntegrationTests/Questions/QuestionUsageTests.cs`: perguntas simultâneas não passam do limite; totais do dia e do mês com virada de dia e de mês, incluindo falhas com consumo
- [X] T036 [P] [US3] Criar `web/src/pages/Settings/AiUsage.test.jsx` e ampliar `web/src/pages/Query/QuestionPanel.test.jsx` com modelo, tokens, custo e horário de nova tentativa

### Implementation for User Story 3

- [X] T037 [US3] Criar `src/QueryAI.Application/Questions/Services/QuestionAdmission.cs` (conferência e gravação serializadas, registrado como singleton) e usá-lo em `QuestionService.cs`
- [X] T038 [US3] Criar `src/QueryAI.Application/AiModels/Dtos/UsageTotalsDto.cs`, `AiUsageDto.cs` e `Services/AiUsageService.cs`, e a rota GET `/api/ai/usage` em `src/QueryAI.Api/Endpoints/AiEndpoints.cs`
- [X] T039 [US3] Criar `web/src/pages/Settings/AiUsage.jsx`, incluir em `AiSettings.jsx` e mostrar o consumo e o horário de nova tentativa em `web/src/pages/Query/QuestionPanel.jsx`

**Checkpoint**: as três histórias completas.

---

## Phase 6: Polish & Cross-Cutting Concerns

- [X] T040 [P] Acrescentar as variáveis de data-model.md em `docker-compose.yml` e `.env.example` (chave vazia, sem `change-me`) e conferir que a instância sobe sem elas
- [X] T041 [P] Atualizar `tests/QueryAI.Api.IntegrationTests/Auth/AuthorizationSweepTests.cs` para 13 rotas sob `/api/connections` e incluir as rotas `/api/ai`; acrescentar a `Operations/MigrationTests.cs` a atualização a partir de `AddQueryRecords` preservando conta, conexões, estrutura, bloqueios e registros (SC-008)
- [X] T042 [P] Atualizar `docs/installation.md` (chave e limite de crédito no provedor, variáveis, modelos, o que é enviado, política de dados, limites, custos, cancelamento e cobrança, saída de rede) e o status em `README.md`
- [X] T043 Executar `dotnet test QueryAI.slnx`, o build release, `cd web && npm test && npm run lint && npm run build` (remover `web/dist`), pacotes vulneráveis e a ausência de comentários
- [X] T044 Executar de ponta a ponta em instância isolada, atualizada a partir da versão anterior, com um provedor falso em contêiner apontado por `QUERYAI_OPENROUTER_BASE_URL`: fluxo, cancelamento através do proxy (SC-005), limites, registros (SC-006), chave ausente dos logs e telas em 360 px; remover só os recursos criados
- [X] T045 Revisar a segurança da chave, do conteúdo enviado, da resposta do modelo e do acesso, registrar em `specs/005-ai-sql-question/security-review.md` e recomendar revisão independente
- [X] T046 Com a chave do usuário e a autorização dele, validar com modelo real o roteiro de `quickstart.md` (SC-003, SC-004 e SC-007) no banco de exemplo e anotar acertos, tempos e custo

---

## Dependencies & Execution Order

```text
Setup → Foundational → US1 → US2 → US3 → Polish
```

- T002 precede T020; se falhar, nada da `Infrastructure/Ai` deve ser feito sem revisar o plano.
- T003 → T004/T005; T005, T006 e T008 → T009 → T010 → T011.
- T020 e T021 → T022 → T023 → T024 → T025 → T026.
- US2 depende do cliente e da tela da US1; US3 depende do registro da US1 e da tela da US2.
- Arquivos compartilhados, sempre em sequência: `QuestionService.cs`, `AiModelService.cs`,
  `AiEndpoints.cs`, `QuestionPanel.jsx`, `ai.js` e os `DependencyInjection.cs`.

## Parallel Opportunities

```text
Foundational: T003, T006, T007 e T012
US1 testes:   T013 a T019
US1 código:   T021
US2 testes:   T027 a T030
US3 testes:   T034 a T036
Polish:       T040, T041 e T042
```

## Implementation Strategy

**MVP verificável**: T001–T026 (US1), com o modelo gravado direto no banco.

**Primeira versão publicável**: T001–T045. A constituição exige a escolha de modelos pela interface
(US2) e os limites e a contabilização de uso (US3). T046 confirma a qualidade com um modelo real.

**Pré-requisitos locais**: Docker, Node.js 24, SDK .NET 10 (ou contêiner do SDK) e, para T002 e
T046, uma chave do OpenRouter.
