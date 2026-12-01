# Tasks: Chat sobre os Dados

**Input**: documentos em `specs/006-chat-conversation/`: [plan.md](./plan.md), [spec.md](./spec.md),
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
- O SQL da IA só chega ao banco pelo serviço de consulta existente.
- Linhas de resultado só vão à IA pelo `ExplanationService`, e só com a explicação ligada.
- Linhas, resultados e explicações nunca vão para logs; linhas nunca são salvas.
- A chave do provedor nunca aparece em respostas, erros, logs, testes ou na conversa.
- Nenhum teste automatizado chama o provedor real.
- Testes em contêiner trabalham sobre uma cópia do projeto sem nenhum arquivo `.env`.
- A instância do usuário não é alterada; recursos temporários são removidos ao final.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode ser feita em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: US1, US2 ou US3

---

## Phase 1: Setup

- [X] T001 Trocar a versão `0.5.0` por `0.6.0` em `Directory.Build.props`, `docker-compose.yml`, `src/QueryAI.Api/Dockerfile`, `web/Dockerfile`, `web/package.json` (com `npm version 0.6.0 --no-git-tag-version`) e `0.5.0-dev` por `0.6.0-dev` em `web/vite.config.js`

---

## Phase 2: Foundational (bloqueia as histórias)

- [X] T002 [P] Criar em `src/QueryAI.Domain/Conversations/` `Enums/ExchangeStatus.cs` (`Pending`, `Completed`, `Rejected`, `ExecutionFailed`, `Unanswerable`, `OffTopic`, `Refused`, `LimitReached`, `ProviderFailed`, `InvalidResponse`, `TimedOut`, `Cancelled`), `Enums/ExplanationStatus.cs` (`None`, `Disabled`, `NoRows`, `Generated`, `Unavailable`, `Cancelled`) e `Errors/ConversationErrors.cs` (`conversation_not_found`)
- [X] T003 [P] Criar `tests/QueryAI.Domain.Tests/Conversations/ConversationTests.cs`, `ConversationExchangeTests.cs` e `ChatSettingsTests.cs` com as regras e transições de data-model.md
- [X] T004 Criar em `src/QueryAI.Domain/Conversations/Entities/` `Conversation.cs` (`ConnectionName` "varchar(80)"; `Title` "primeira pergunta em uma linha, cortada sem partir símbolo", 80; `UpdatedAtUtc` "última troca"), `ConversationExchange.cs` (`Question` "1 a 2.000 caracteres"; começa `Pending` e é concluída uma vez; `Completed`, `Rejected` e `ExecutionFailed` têm `Sql`; `RowCount` "só em `Completed`"; `Explanation` "só em `Generated`, até 4.000 caracteres"; `RowsExplained` "só em `Generated`"; tokens e custo "padrão 0"; "Caractere nulo vira `U+FFFD` nos textos") e `ChatSettings.cs` (linha única, `ExplanationEnabled` "sem linha, vale `true`")
- [X] T005 [P] Acrescentar em `src/QueryAI.Domain/Questions/Entities/QuestionRecord.cs` a soma do consumo da explicação, "uma vez, em pergunta `Answered`", com testes em `tests/QueryAI.Domain.Tests/Questions/QuestionRecordTests.cs`
- [X] T006 Criar `IConversationRepository.cs` (incluir, buscar com as trocas, listar "200 mais recentes", remover) e `IChatSettingsRepository.cs` em `src/QueryAI.Application/Abstractions/Persistence/Interfaces/`, acrescentar a `IQuestionRecordRepository.cs` a busca rastreada para alteração e atualizar os repositórios em memória de `tests/QueryAI.Application.Tests/Fakes/`
- [X] T007 Criar em `src/QueryAI.Infrastructure/Persistence/` as configurações das tabelas `conversations`, `conversation_exchanges` (exclusão em cascata, enums como texto, `cost` "numeric(20,10)", índices de data-model.md) e `chat_settings`, os `DbSet` em `Contexts/AppDbContext.cs`, os repositórios em `Repositories/` e o registro em `DependencyInjection.cs`
- [X] T008 Gerar a migration aditiva `AddConversations` em `src/QueryAI.Infrastructure/Persistence/Migrations/` com o comando `dotnet ef` do `README.md`

**Checkpoint**: solução compila, migration aplicada e testes anteriores passam (exceto o de contrato).

---

## Phase 3: User Story 1 - Perguntar no chat e receber texto e tabela (Priority: P1) 🎯 MVP

**Goal**: enviar uma pergunta na aba Chat e receber, por etapas, o SQL, a tabela e a explicação.

**Independent Test**: no banco de exemplo, com o provedor substituído, perguntar e conferir a ordem
dos eventos, a tela e tudo o que foi enviado.

### Tests for User Story 1

- [X] T009 [P] [US1] Criar `tests/QueryAI.Application.Tests/Conversations/ExplanationServiceTests.cs` conforme `contracts/explanation.md`: somente `question`, `sql`, `columns` e `rows`; até 50 linhas, 500 caracteres por célula e 20.000 no total, linhas inteiras e na ordem; instrução de resultado parcial; sem chamada quando não há linhas ou nenhuma cabe; sem ferramentas; esquema quando o modelo oferece e bloco de código tolerado quando não; formatos inválidos e vazios; corte em 4.000; falha, limite do provedor e prazo de 60 s viram indisponível mantendo o consumo; cancelamento propagado
- [X] T010 [P] [US1] Estender `tests/QueryAI.Application.Tests/Questions/SqlGenerationServiceTests.cs` e `QuestionServiceTests.cs`: no chat, esquema com `off_topic`, e `off_topic` ou nenhuma tabela descrita marcam o resultado como fora do assunto descartando o texto da IA; fora do chat nada muda
- [X] T011 [P] [US1] Criar `tests/QueryAI.Application.Tests/Conversations/ChatServiceTests.cs`: entrada inválida, conexão inexistente ou SQL Server antes de qualquer evento; ordem e conteúdo dos eventos de `contracts/events.md`; troca salva antes da primeira chamada e a cada etapa; execução só com `Answered`, ligada à pergunta; sem explicação em recusa, falha ou sem linhas; consumo somado uma vez ao registro da pergunta; uma admissão por mensagem; cancelamento em cada etapa e abandono do fluxo gravam o que existe; erro inesperado emite `failed`; log com `ConversationId` e sem linhas, explicação ou pergunta
- [X] T012 [P] [US1] Estender `tests/QueryAI.Api.IntegrationTests/Infrastructure/FakeOpenRouterHandler.cs` para responder à explicação e criar em `tests/QueryAI.Api.IntegrationTests/Conversations/` `ChatTestBase.cs` (lê os eventos) e `ChatFlowTests.cs`: eventos em ordem com `X-Accel-Buffering: no`, registros ligados, resultado vazio, sem chave e sem modelo, conta e header CSRF, cancelamento durante a explicação
- [X] T013 [P] [US1] Criar `tests/QueryAI.Api.IntegrationTests/Conversations/ChatPrivacyTests.cs`: no máximo 50 linhas enviadas; nenhum valor bloqueado, dado de conexão ou segredo (SC-001); instruções maliciosas dentro de valores não geram outras chamadas nem consultas; nenhuma linha ou explicação em logs, `question_records` ou `query_records` (SC-002)
- [X] T014 [P] [US1] Criar `web/src/api/eventStream.test.js` (eventos partidos entre blocos, vários por bloco, erro antes do fluxo, fim sem `done`, cancelamento) e `web/src/pages/Chat/ChatPage.test.jsx` conforme `contracts/ui-routes.md`: avisos antes do envio, conexão, modelo, etapas, tabela antes da explicação, ordem texto, tabela e SQL recolhido, aviso de linhas consideradas, recusa, fora do assunto, falha da explicação, cancelar em cada etapa, sair da tela e 2.000 caracteres

### Implementation for User Story 1

- [X] T015 [US1] Alterar em `src/QueryAI.Application/Questions/` `Models/GenerationInput.cs`, `Policies/SqlAnswerSchema.cs`, `Policies/QuestionInstructions.cs`, `Services/SqlGenerationService.cs`, `Services/QuestionService.cs` e `Dtos/QuestionResultDto.cs` para a pergunta vinda do chat e o desfecho fora do assunto (research R4)
- [X] T016 [US1] Criar em `src/QueryAI.Application/Conversations/` `Policies/ExplanationInstructions.cs`, `Policies/ExplanationSchema.cs`, `Policies/ExplanationInput.cs` (seleção das linhas com os limites), os tipos em `Models/` e `Services/ExplanationService.cs`
- [X] T017 [US1] Criar em `src/QueryAI.Application/Conversations/` `Requests/`, `Validations/`, `Dtos/` dos eventos e `Services/ChatService.cs`, que valida antes de iniciar o fluxo e chama `QuestionService`, `QueryService` e `ExplanationService` diretamente, lendo a preferência no servidor; registrar em `DependencyInjection.cs`
- [X] T018 [US1] Criar `src/QueryAI.Api/Endpoints/ConversationEndpoints.cs` (POST `/api/conversations` e POST `/api/conversations/{id}/messages`, em eventos, com `X-Accel-Buffering: no`; confirmar a API de eventos do ASP.NET Core 10 com as opções de JSON, research R1) e `ChatSettingsEndpoints.cs` (GET `/api/chat/settings`), exigindo a conta, e mapear em `Program.cs`
- [X] T019 [US1] Criar `web/src/api/eventStream.js` (leitura por `fetch`, com o header CSRF e os erros do cliente HTTP) e `web/src/api/conversations.js`
- [X] T020 [US1] Substituir `web/src/pages/Chat/ChatPage.jsx` e criar na mesma pasta o formulário, as mensagens, os avisos e os textos por código, reaproveitando `ResultTable` e `RejectionNotice`; incluir a rota `/chat/:id` em `web/src/app/router.jsx` e ajustar `web/src/app/guards.test.jsx`
- [X] T021 [US1] Remover de `web/src/pages/Query/` o painel de perguntas (`QuestionPanel`, `QuestionForm`, `QuestionAnswer`, `questionMessages`, estilos e testes) e `web/src/api/questions.js`, ajustar `QueryPage.jsx` com o link "Perguntar no chat" (`/chat?conexao=<id>`) e os testes da tela, mantendo a operação da API (research R2)

**Checkpoint**: US1 verificável com o provedor substituído. **Não publicar sem US2 e US3.**

---

## Phase 4: User Story 2 - Continuar e retomar conversas (Priority: P2)

**Goal**: contexto entre perguntas e conversas salvas para listar, reabrir, continuar e apagar.

**Independent Test**: perguntar, complementar, reabrir, obter a tabela de novo e apagar.

### Tests for User Story 2

- [X] T022 [P] [US2] Criar `tests/QueryAI.Application.Tests/Conversations/ConversationContextTests.cs`: só trocas `Completed` cujo SQL ainda passa pelo validador; "10" mais recentes e "10.000" caracteres, descartando as mais antigas; ordem cronológica; só pergunta e SQL, nas duas fases; nenhuma linha nem explicação
- [X] T023 [P] [US2] Criar `tests/QueryAI.Application.Tests/Conversations/ConversationServiceTests.cs`: lista ordenada e limitada, conexão removida, detalhe com totais, exclusão e conversa inexistente
- [X] T024 [P] [US2] Criar `tests/QueryAI.Api.IntegrationTests/Conversations/ConversationEndpointTests.cs` e `ConversationContextFlowTests.cs`: operações e códigos de `contracts/openapi.yaml`; o complemento envia a pergunta e o SQL anteriores; item bloqueado depois sai do contexto; apagar remove as trocas e mantém os registros; conexão removida permite ler e apagar, não continuar; reabrir não chama a IA
- [X] T025 [P] [US2] Criar `web/src/pages/Chat/ConversationList.test.jsx` e `ReopenedExchange.test.jsx`: lista, nova conversa, apagar com confirmação, textos sem tabela, "Mostrar resultado" com o aviso de mudança de dados, recusa ao mostrar, conexão removida e troca de conversa cancelando a resposta

### Implementation for User Story 2

- [X] T026 [US2] Criar `src/QueryAI.Application/Conversations/Services/ConversationContext.cs`, acrescentar o histórico a `Questions/Models/GenerationInput.cs`, `Policies/StructureContext.cs`, `Policies/QuestionInstructions.cs` e `Services/SqlGenerationService.cs` (campo `history` de `contracts/explanation.md`) e usá-lo em `ChatService.cs`
- [X] T027 [US2] Criar `src/QueryAI.Application/Conversations/Services/ConversationService.cs` e os `Dtos/`, e as rotas GET `/api/conversations`, GET e DELETE `/api/conversations/{id}` em `src/QueryAI.Api/Endpoints/ConversationEndpoints.cs`
- [X] T028 [US2] Criar em `web/src/pages/Chat/` a lista de conversas, a confirmação de exclusão e a troca reaberta com "Mostrar resultado" (por `executeStatement` com `questionId`), e completar `web/src/api/conversations.js`

**Checkpoint**: conversas com contexto, salvas e apagáveis.

---

## Phase 5: User Story 3 - Controlar a explicação e acompanhar o uso (Priority: P3)

**Goal**: desligar a explicação de forma permanente e ver o consumo da conversa.

**Independent Test**: desligar, perguntar, conferir que nenhuma linha saiu; reiniciar e conferir.

### Tests for User Story 3

- [X] T029 [P] [US3] Criar `tests/QueryAI.Application.Tests/Conversations/ChatSettingsServiceTests.cs` e estender `ChatServiceTests.cs`: padrão ligado, gravação, troca `Disabled` sem chamada de explicação
- [X] T030 [P] [US3] Criar `tests/QueryAI.Api.IntegrationTests/Conversations/ChatSettingsTests.cs`: desligada, nenhum pedido contém linhas; permanece após reiniciar a aplicação; entrada inválida, conta e header CSRF; totais da conversa somam a explicação
- [X] T031 [P] [US3] Criar `web/src/pages/Chat/ExplanationToggle.test.jsx`: interruptor, aviso some e volta, aviso de coleta, falha ao salvar e consumo por resposta e total

### Implementation for User Story 3

- [X] T032 [US3] Criar `src/QueryAI.Application/Conversations/Services/ChatSettingsService.cs`, `Requests/` e `Dtos/`, e a rota PUT `/api/chat/settings` em `src/QueryAI.Api/Endpoints/ChatSettingsEndpoints.cs`
- [X] T033 [US3] Criar em `web/src/pages/Chat/` o interruptor "Explicar resultados" e o consumo por resposta e da conversa, e completar `web/src/api/conversations.js`

**Checkpoint**: as três histórias completas.

---

## Phase 6: Polish & Cross-Cutting Concerns

- [X] T034 [P] Atualizar `tests/QueryAI.Api.IntegrationTests/Auth/AuthorizationSweepTests.cs` com as rotas novas e acrescentar a `Operations/MigrationTests.cs` a atualização a partir de `AddAiQuestions` preservando conta, conexões, estrutura, bloqueios, modelos e registros (SC-008)
- [X] T035 [P] Atualizar `docs/installation.md` (chat, o que é enviado para explicar, como desligar, conversas salvas e exclusão, ausência de tabelas salvas, consumo de chamadas, coleta de dados) e o status em `README.md`
- [X] T036 Executar `dotnet test QueryAI.slnx`, o build release, `cd web && npm test && npm run lint && npm run build` (remover `web/dist`), `npx prettier --check .`, pacotes vulneráveis e a ausência de comentários
- [X] T037 Executar de ponta a ponta em instância isolada, atualizada a partir da versão anterior, com o provedor falso: eventos chegando um a um através do proxy, cancelamento por etapa (SC-006), contexto, reabertura (SC-007), exclusão, explicação desligada, logs sem dados e telas em 360 px; remover só os recursos criados
- [X] T038 Revisar a segurança do envio de resultados, do histórico enviado, das conversas salvas, do fluxo de eventos e do acesso, registrar em `specs/006-chat-conversation/security-review.md` e recomendar revisão independente
- [X] T039 Com a chave do usuário e a autorização dele, validar com modelo real o roteiro de `quickstart.md` (SC-003, SC-004 e SC-005) no banco de exemplo e registrar em `specs/006-chat-conversation/validation.md`

---

## Dependencies & Execution Order

```text
Setup → Foundational → US1 → US2 → US3 → Polish
```

- T002 → T003/T004; T004 e T005 → T006 → T007 → T008.
- T015 e T016 → T017 → T018 → T019 → T020 → T021.
- US2 depende do fluxo e da tela da US1; US3 depende do `ChatService` da US1 e dos totais da US2.
- Arquivos compartilhados, sempre em sequência: `ChatService.cs`, `ChatPage.jsx`,
  `conversations.js`, `ConversationEndpoints.cs`, `SqlGenerationService.cs` e os
  `DependencyInjection.cs`.

## Parallel Opportunities

```text
Foundational: T002 e T005
US1 testes:   T009 a T014
US2 testes:   T022 a T025
US3 testes:   T029 a T031
Polish:       T034 e T035
```

## Implementation Strategy

**MVP verificável**: T001–T021 (US1): pergunta, tabela e explicação, sem contexto.

**Primeira versão publicável**: T001–T038. Sem a US2 não há conversa, e sem a US3 o usuário não
consegue impedir o envio de resultados. T039 confirma a qualidade com um modelo real.

**Pré-requisitos locais**: Docker, Node.js 24, SDK .NET 10 (ou contêiner do SDK) e, para T039, uma
chave do OpenRouter.

---

## Ajuste pedido após a entrega (2026-11-30)

- [X] T040 Mostrar a resposta só depois de completa, com o chat em tela cheia e Enter para enviar (FR-003, FR-025, FR-026), com testes em `web/src/pages/Chat/`

