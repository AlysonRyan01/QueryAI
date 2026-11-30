# Data Model: Execução Segura de Consultas

Uma migration nova, apenas aditiva (`AddQueryRecords`).

## QueryRecord → `query_records`

| Campo | Tipo | Regras |
|---|---|---|
| `id` | uuid | PK |
| `connection_id` | uuid | obrigatório; sem chave estrangeira, o registro sobrevive à remoção |
| `connection_name` | varchar(80) | obrigatório |
| `user_id` | uuid null | conta que executou; sem chave estrangeira |
| `statement` | text | texto digitado, 1 a 20.000 caracteres; caractere nulo vira `U+FFFD` |
| `executed_statement` | text null | comando enviado; nulo quando recusado antes |
| `status` | varchar(30) | `Running` e os valores de R10, mais `Cancelled` |
| `rejection_code` | varchar(40) null | só em `Rejected` |
| `message` | text null | só em `Rejected`: motivo da recusa |
| `row_count` | int null | só em `Succeeded` |
| `truncated` | boolean | padrão `false` |
| `duration_ms` | bigint null | nulo enquanto `Running` |
| `created_at_utc` | timestamptz | índice |

Os dados retornados nunca são gravados. A mensagem de erro do banco pode citar valores das
tabelas, por isso aparece na resposta e não é gravada.

### Transições

```text
Running → Succeeded | Rejected | Failed | TimedOut | Cancelled
        | CredentialsRejected | Unreachable | CredentialsUnreadable
```

## Escopo da consulta (em memória)

Montado a partir de `database_objects` e `database_columns` de uma conexão com estrutura lida e não
desatualizada: itens não bloqueados com as colunas não bloqueadas, na ordem; itens e colunas
bloqueados são conhecidos apenas para explicar a recusa.

## Códigos de recusa

`invalid_syntax`, `multiple_statements`, `not_read_only`, `unsupported_construct`,
`function_not_allowed`, `schema_required`, `item_not_in_structure`, `item_blocked`,
`structure_never_read`, `structure_outdated`, `structure_changed`, `user_can_write`,
`internal_table`.
