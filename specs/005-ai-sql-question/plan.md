# Implementation Plan: Pergunta em Linguagem Natural

**Branch**: `005-ai-sql-question` | **Date**: 2026-11-30 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/005-ai-sql-question/spec.md`

## Summary

O backend pergunta ao OpenRouter em duas fases: primeiro o modelo recebe apenas os nomes das tabelas
liberadas e pede, por uma ferramenta, os detalhes das que interessam; depois recebe a pergunta com
essas colunas e responde em formato fixo, conferido pelo backend, com um SQL ou uma explicação. O SQL volta à tela e é
executado pela operação de consulta que já existe, com todas as proteções. Modelos são escolhidos
pela interface, e cada pergunta registra modelo, consumo e custo. Decisões em
[research.md](./research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (backend); JavaScript ES2023 + JSX, React 19 (frontend)

**Primary Dependencies**: as das features anteriores; nenhum pacote novo (`HttpClient` e
`System.Text.Json` do framework)

**Storage**: PostgreSQL 17 interno (duas tabelas novas e uma coluna)

**Testing**: xUnit v3, Shouldly, Testcontainers.PostgreSql, WebApplicationFactory com um substituto
do provedor; Vitest + React Testing Library

**Target Platform**: contêineres Linux amd64, navegadores modernos; saída HTTPS da API para
`openrouter.ai`

**Project Type**: aplicação web (API + SPA) self-hosted

**Performance Goals**: resultado em até 30 s em 9 de 10 perguntas de referência (SC-004); tela
livre em até 2 s após cancelar (SC-005)

**Constraints**: 60 s para a IA; pergunta de até 2.000 caracteres; contexto de até 60.000
caracteres; 8.000 tokens de saída por chamada; 3 rodadas da ferramenta; 10 perguntas por minuto e
200 por dia; chave só na configuração do operador

**Scale/Scope**: uma conta; 1 painel na tela de consulta e 1 seção em Configurações; 7 operações de
API novas e 1 alterada

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Versão 5.0.0.

| Princípio | Avaliação | Status |
|---|---|---|
| I. SQL seguro | O SQL da IA só é executado pela operação de consulta da feature 004, sem caminho novo (R6) | ✅ |
| II. IA mediada | O modelo só age pela ferramenta `describe_tables`, tipada, validada e limitada ao escopo; resposta conferida contra esquema fixo, com saída estruturada quando o modelo a oferece; sem credenciais, hosts ou dados no que é enviado; nomes tratados como dados; SQL exibido; sem autocorreção | ✅ |
| III. Clean Architecture | Abstrações de IA na `Application`, OpenRouter na `Infrastructure`, regras de dialeto atrás de interface; chamadas diretas; um tipo por arquivo | ✅ |
| IV. Extensibilidade | Modelos em lista com padrão, geridos pela tela, validados (ferramentas), com o suporte a saída estruturada gravado, e registrados por pergunta | ✅ |
| V. Testes | Substituto determinístico do provedor; coleção de respostas maliciosas; captura de tudo o que é enviado; integração com PostgreSQL real; nenhuma chamada paga automática | ✅ |
| VI. Usuário único e segredos | Provedores sem coleta de dados por padrão, relaxável só pelo operador e avisado na tela; chave por variável de ambiente, fora de respostas e logs; sem identificação do app ou da instância no provedor; entrada validada; exige a conta | ✅ |
| VII. Async/cancelável | Streaming para que o cancelamento interrompa a geração; prazo de 60 s; sem nova tentativa em chamadas pagas (R4) | ✅ |
| VIII. Observabilidade | Log por pergunta com modelo, desfecho, tokens, custo e duração; métricas no `Meter` `QueryAI.Ai`; sem o texto da pergunta | ✅ |
| IX. Custos de IA | Consumo por pergunta e totais; limites configuráveis de frequência, cota diária, rodadas e tokens; contexto seletivo | ✅ |
| X. Incremental/simplicidade | Sem pacote, cache externo, fila ou conversa; catálogo de modelos em memória | ✅ |
| Distribuição self-hosted | Migration aditiva; configuração nova toda opcional; sem chave a instância funciona como hoje | ✅ |
| Quality gates | OpenAPI atualizado; revisão de segurança obrigatória (chave, conteúdo enviado e resposta do modelo) | ✅ |

**Riscos registrados**: com a coleta permitida, o conteúdo enviado pode ser usado em treinamento;
modelos sem saída estruturada falham mais; cancelar não interrompe a cobrança em alguns
provedores; a política de dados é a declarada pelos provedores; a estrutura não informa chaves
estrangeiras, e o modelo deduz junções pelos nomes.

**Pós-design (Fase 1)**: reavaliado. Nenhuma operação nova executa SQL. Complexity Tracking não é
necessário.

## Project Structure

### Documentation (this feature)

```text
specs/005-ai-sql-question/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── openrouter-notes.md
├── contracts/
│   ├── openapi.yaml
│   ├── openrouter.md
│   └── ui-routes.md
├── checklists/requirements.md
└── tasks.md             # gerado por /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── QueryAI.Domain/
│   ├── AiModels/          # Entities/AiModel, Errors/
│   └── Questions/         # Entities/QuestionRecord, Enums/, Errors/
├── QueryAI.Application/
│   ├── Abstractions/
│   │   ├── Ai/            # Interfaces/IAiChatClient, IAiModelCatalog; Models/ Exceptions/
│   │   ├── Databases/     # Interfaces/ISqlPromptRules
│   │   └── Persistence/   # Interfaces/ dos dois repositórios
│   ├── AiModels/          # Services/AiModelService, AiUsageService; Requests/ Validations/ Dtos/
│   └── Questions/         # Services/QuestionService, SqlGenerationService, QuestionAdmission,
│                          # QuestionMetrics; Requests/ Validations/ Dtos/ Models/ Policies/ Settings/
├── QueryAI.Infrastructure/
│   ├── Ai/                # Services/ (cliente, leitor do streaming, catálogo), Models/, Settings/
│   ├── Databases/         # Services/PostgreSqlPromptRules
│   └── Persistence/       # Configurations/ Repositories/ Migrations/
└── QueryAI.Api/
    ├── Endpoints/         # AiEndpoints, QuestionEndpoints
    └── Validations/       # validadores das configurações de IA

tests/
├── QueryAI.Domain.Tests/{AiModels,Questions}/
├── QueryAI.Application.Tests/{AiModels,Questions}/
├── QueryAI.Infrastructure.Tests/Ai/
└── QueryAI.Api.IntegrationTests/{AiModels,Questions}/

web/src/
├── api/{ai,questions}.js
└── pages/
    ├── Query/             # QuestionPanel.jsx e mensagens
    └── Settings/          # AiSettings.jsx
```

**Structure Decision**: dois contextos novos (`AiModels` e `Questions`), nos moldes dos existentes.

**Arquivos existentes a ajustar**: `QueryRecord` e `QueryService` (ligação com a pergunta),
`ExecuteStatementRequest`, `AppDbContext.cs`, os `DependencyInjection.cs`, `OptionsRegistration.cs`,
`Program.cs`, `QueryPage.jsx`, `SettingsPage.jsx`, `queries.js`, a varredura de autorização,
`.env.example`, `docker-compose.yml`, `README.md`, `docs/installation.md` e a versão para `0.5.0`.

## Complexity Tracking

Sem desvios.
