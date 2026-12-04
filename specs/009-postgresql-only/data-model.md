# Data Model: Somente PostgreSQL

## Conexão (`database_connections`)

| Campo | Mudança |
|---|---|
| `kind` | único valor válido: `PostgreSql`; coluna e tamanho inalterados |
| demais | inalterados |

## Migration de dados

| Antes | Depois |
|---|---|
| linhas com `kind = 'SqlServer'`, incluindo a senha criptografada | apagadas |
| objetos e colunas de estrutura dessas conexões, se houver | apagados por cascata |
| registros de consultas, perguntas e auditoria | preservados |
| linhas `PostgreSql` e tudo ligado a elas | inalterados |

A migration não altera o esquema e não tem reversão: voltar de versão exige restaurar o backup.
