# Data Model: Conexões com Bancos de Dados

Banco interno PostgreSQL, snake_case, ids `Guid` v7. Uma migration nova, apenas aditiva
(`AddDatabaseConnections`).

## DatabaseConnection → `database_connections`

| Campo | Tipo | Regras |
|---|---|---|
| `id` | uuid | PK |
| `name` | varchar(80) | obrigatório, 2 a 80 após remover espaços das pontas |
| `normalized_name` | varchar(80) | maiúsculas; índice único |
| `description` | varchar(500) | opcional |
| `kind` | varchar(20) | `PostgreSql` \| `SqlServer` |
| `host` | varchar(253) | letras, dígitos, `.` `-` `_` `:`; não começa por `-` |
| `port` | int | 1 a 65535 |
| `database_name` | varchar(128) | obrigatório |
| `username` | varchar(128) | obrigatório |
| `password_ciphertext` | bytea | obrigatório; só a Infrastructure decifra |
| `use_encryption` | boolean | |
| `created_at_utc`, `updated_at_utc` | timestamptz | |

Senha informada: 1 a 1024 caracteres, sem remoção de espaços, obrigatória na criação e na edição.

Remover apaga a linha. Não há estados.

## SecurityAuditEvent (existente)

Novos valores de `event_type`: `ConnectionCreated`, `ConnectionUpdated`, `ConnectionRemoved`.
`details`: `connectionId` e `connectionName`. Sem chave estrangeira para a conexão e sem mudança
de esquema.
