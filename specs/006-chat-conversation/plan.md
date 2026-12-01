# Implementation Plan: Chat sobre os Dados

**Branch**: `006-chat-conversation` | **Date**: 2026-11-30 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/006-chat-conversation/spec.md`

## Summary

Cada mensagem do chat é uma única requisição cuja resposta chega em eventos: o SQL gerado, o
resultado da execução e a explicação. O backend encadeia os serviços que já existem (geração do SQL
e execução protegida) e acrescenta uma chamada à IA que recebe no máximo 50 linhas para explicar. O
contexto leva só perguntas e SQL anteriores que ainda passam pelas verificações atuais. Conversas
são salvas sem as tabelas. Decisões em [research.md](./research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (backend); JavaScript ES2023 + JSX, React 19 (frontend)

**Primary Dependencies**: as das features anteriores; nenhum pacote novo (eventos pelo ASP.NET Core,
leitura por `fetch`)

**Storage**: PostgreSQL 17 interno (três tabelas novas)

**Testing**: xUnit v3, Shouldly, Testcontainers.PostgreSql, WebApplicationFactory com o substituto
do provedor; Vitest + React Testing Library

**Target Platform**: contêineres Linux amd64, navegadores modernos

**Project Type**: aplicação web (API + SPA) self-hosted

**Performance Goals**: tabela em até 30 s e explicação em até 60 s em 9 de 10 perguntas (SC-004);
cancelamento em até 2 s (SC-006); reabrir em até 2 s (SC-007)

**Constraints**: prazos de 60 s (geração), 45 s (execução) e 60 s (explicação); até 50 linhas,
20.000 caracteres e 500 por célula na explicação; contexto de 10 trocas e 10.000 caracteres;
nenhum resultado salvo ou registrado em log

**Scale/Scope**: uma conta; 1 tela substituída; 1 painel removido; 7 operações de API novas

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Versão 5.0.0.

| Princípio | Avaliação | Status |
|---|---|---|
| I. SQL seguro | O chat executa pelo serviço de consulta existente; nenhum caminho novo até o banco; cada execução registrada | ✅ |
| II. IA mediada | Geração como na feature 005; a explicação não tem ferramentas, é conferida contra esquema fixo e não gera ações; linhas, nomes e histórico vão como dados; SQL exibido; sem credenciais | ✅ |
| III. Clean Architecture | Serviço `ChatService` chama os serviços da Application diretamente; contexto `Conversations`; eventos HTTP só na `Api`; sem despacho de eventos em processo | ✅ |
| IV. Extensibilidade | Mesma abstração de IA; modelo escolhido por pergunta e gravado na conversa | ✅ |
| V. Testes | Provedor substituído, captura do que é enviado, instruções maliciosas em dados, integração com PostgreSQL real; nenhuma chamada paga automática | ✅ |
| VI. Usuário único e segredos | Exige a conta; política de coleta do operador com aviso na tela; entrada validada | ✅ |
| VII. Async/cancelável | Um cancelamento interrompe a etapa em curso, no provedor ou no banco; cada etapa com prazo | ✅ |
| VIII. Observabilidade | Logs com `ConversationId`; sem explicações, linhas ou perguntas | ✅ |
| IX. Custos de IA | Consumo por resposta, conversa e totais; limites existentes; contexto seletivo; só as linhas necessárias à explicação | ✅ |
| X. Incremental/simplicidade | Reaproveita geração, execução, registros e tabela; sem pacote, fila ou conexão permanente | ✅ |
| Distribuição self-hosted | Migration aditiva; nenhuma configuração nova | ✅ |
| Quality gates | OpenAPI atualizado; revisão de segurança obrigatória (envio de resultados, histórico e conversas salvas) | ✅ |

**Riscos registrados**: dados do resultado passam a sair do servidor e, com a coleta permitida,
podem ser usados em treinamento; textos salvos podem citar valores; a explicação pode errar; cada
resposta usa mais uma chamada.

**Pós-design (Fase 1)**: reavaliado. Linhas de resultado só chegam à IA pela explicação, com o
limite e a preferência conferidos no servidor. Complexity Tracking não é necessário.

## Project Structure

### Documentation (this feature)

```text
specs/006-chat-conversation/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── openapi.yaml
│   ├── events.md
│   ├── explanation.md
│   └── ui-routes.md
├── checklists/requirements.md
└── tasks.md             # gerado por /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── QueryAI.Domain/
│   └── Conversations/     # Entities/Conversation, ConversationExchange, ChatSettings;
│                          # Enums/ Errors/
├── QueryAI.Application/
│   ├── Abstractions/Persistence/   # Interfaces/ dos repositórios
│   ├── Conversations/     # Services/ChatService, ConversationService, ExplanationService,
│   │                      # ConversationContext; Requests/ Validations/ Dtos/ Models/ Policies/
│   └── Questions/         # histórico e assunto fora do escopo na geração
├── QueryAI.Infrastructure/
│   └── Persistence/       # Configurations/ Repositories/ Migrations/
└── QueryAI.Api/
    └── Endpoints/         # ConversationEndpoints, ChatSettingsEndpoints

tests/
├── QueryAI.Domain.Tests/Conversations/
├── QueryAI.Application.Tests/Conversations/
└── QueryAI.Api.IntegrationTests/Conversations/

web/src/
├── api/{conversations,eventStream}.js
└── pages/
    ├── Chat/              # tela, lista, mensagens, formulário
    └── Query/             # painel de perguntas removido
```

**Structure Decision**: um contexto novo, `Conversations`, nos moldes dos existentes.

**Arquivos existentes a ajustar**: `QuestionService`, `SqlGenerationService`, instruções e esquema da
resposta, `QuestionRecord` (consumo da explicação), `AppDbContext.cs`, os `DependencyInjection.cs`,
`Program.cs`, `ChatPage.jsx`, `QueryPage.jsx`, `router.jsx`, os testes de rotas e de autorização,
`README.md`, `docs/installation.md` e a versão para `0.6.0`.

## Complexity Tracking

Sem desvios.
