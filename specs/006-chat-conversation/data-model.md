# Data Model: Chat sobre os Dados

## Tabela `conversations`

| Coluna | Tipo | Regras |
|---|---|---|
| `id` | uuid | PK |
| `connection_id` | uuid | sem chave estrangeira, a conversa sobrevive à remoção da conexão |
| `connection_name` | varchar(80) | obrigatório |
| `user_id` | uuid null | sem chave estrangeira |
| `title` | varchar(80) | primeira pergunta em uma linha, cortada sem partir símbolo |
| `created_at_utc` | timestamptz | |
| `updated_at_utc` | timestamptz | última troca; índice, ordena a lista |

## Tabela `conversation_exchanges`

| Coluna | Tipo | Regras |
|---|---|---|
| `id` | uuid | PK; ordem cronológica |
| `conversation_id` | uuid | chave estrangeira com exclusão em cascata; índice |
| `question` | text | 1 a 2.000 caracteres |
| `status` | varchar(30) | ver abaixo |
| `message` | text null | motivo ou orientação, texto do sistema ou da IA em `Unanswerable` |
| `sql` | text null | quando houve SQL gerado |
| `row_count` | int null | só em `Completed` |
| `result_truncated` | boolean | padrão `false` |
| `explanation_status` | varchar(30) | ver abaixo |
| `explanation` | text null | só em `Generated`, até 4.000 caracteres |
| `rows_explained` | int null | só em `Generated` |
| `model_id` | varchar(200) null | |
| `question_record_id` | uuid null | sem chave estrangeira |
| `query_record_id` | uuid null | registro da execução, sem chave estrangeira |
| `input_tokens` | int | padrão 0; geração mais explicação |
| `output_tokens` | int | padrão 0 |
| `cost` | numeric(20,10) | padrão 0 |
| `created_at_utc` | timestamptz | |

Nunca guarda linhas de resultado. Caractere nulo vira `U+FFFD` nos textos.

### Situações da troca

```text
Pending → Completed | Rejected | ExecutionFailed | Unanswerable | OffTopic | Refused
        | LimitReached | ProviderFailed | InvalidResponse | TimedOut | Cancelled
```

`Completed`, `Rejected` e `ExecutionFailed` têm `sql`.

### Situações da explicação

| Valor | Quando |
|---|---|
| `None` | não houve resultado a explicar |
| `Disabled` | desligada pelo usuário |
| `NoRows` | resultado vazio |
| `Generated` | texto disponível |
| `Unavailable` | falha, limite, demora, formato ou linhas que não cabem |
| `Cancelled` | cancelada antes de ficar pronta |

## Tabela `chat_settings`

| Coluna | Tipo | Regras |
|---|---|---|
| `id` | smallint | PK, sempre 1 |
| `explanation_enabled` | boolean | sem linha, vale `true` |

Nenhuma outra linha é aceita na tabela `chat_settings`.

## Alteração em `question_records`

Sem coluna nova: o consumo da explicação é somado a `input_tokens`, `output_tokens` e `cost`, uma
vez, em pergunta `Answered`.

## Limites fixos

| Item | Valor |
|---|---|
| Trocas no contexto | 10 |
| Caracteres do contexto | 10.000 |
| Linhas para explicar | 50 |
| Caracteres por célula | 500 |
| Caracteres das linhas | 20.000 |
| Caracteres da explicação | 4.000 |
| Conversas listadas | 200 mais recentes |
