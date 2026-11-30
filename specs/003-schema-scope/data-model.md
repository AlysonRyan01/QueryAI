# Data Model: Estrutura do Banco e Escopo de Consulta

Uma migration nova, apenas aditiva (`AddDatabaseStructure`).

## DatabaseConnection (existente) — campos novos

| Campo | Tipo | Regras |
|---|---|---|
| `structure_read_at_utc` | timestamptz null | última leitura bem-sucedida; nulo = nunca lida |
| `structure_outdated` | boolean | padrão `false`; ver research R8 |

## DatabaseObject → `database_objects`

| Campo | Tipo | Regras |
|---|---|---|
| `id` | uuid | PK |
| `connection_id` | uuid | FK para `database_connections`, exclusão em cascata |
| `schema_name` | varchar(128) | obrigatório |
| `name` | varchar(128) | obrigatório; único por (`connection_id`, `schema_name`, `name`) |
| `kind` | varchar(10) | `Table` \| `View` |
| `is_excluded` | boolean | padrão `false` |

## DatabaseColumn → `database_columns`

| Campo | Tipo | Regras |
|---|---|---|
| `id` | uuid | PK |
| `object_id` | uuid | FK para `database_objects`, exclusão em cascata |
| `name` | varchar(128) | obrigatório; único por (`object_id`, `name`) |
| `data_type` | text | texto do PostgreSQL, ex.: `character varying(80)` |
| `ordinal` | int | posição no objeto |
| `is_excluded` | boolean | padrão `false` |

**Consultável**: coluna de um objeto não bloqueado e ela mesma não bloqueada. As duas marcas são
independentes. As próximas etapas só consideram itens de uma estrutura com
`structure_outdated = false`; o que não está na estrutura está fora do escopo.

## Mesclagem

| Situação | Resultado |
|---|---|
| existe na cópia e na leitura | mantém `id` e `is_excluded`; atualiza `kind`, `data_type`, `ordinal` |
| só na leitura | insere com `is_excluded = false` |
| só na cópia | apaga; se estava bloqueado, entra na lista de bloqueios descartados |

Gravada em uma única transação, junto com `structure_read_at_utc` e `structure_outdated = false`.

## SecurityAuditEvent (existente)

Novo `event_type`: `ConnectionScopeChanged`. `details`: `connectionId`, `connectionName`, `item`
(`schema.objeto` ou `schema.objeto.coluna`) e `isExcluded`. Repetir o mesmo valor não gera evento.
