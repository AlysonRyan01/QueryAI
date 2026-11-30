# Research: Estrutura do Banco e Escopo de Consulta (003-schema-scope)

## R1. Abstração de leitura

- **Decision**: nova interface `ISchemaReader` na `Application` (`Kind` e `ReadAsync`), com uma só
  implementação, `PostgreSqlSchemaReader`. Sem leitor para o tipo da conexão, o serviço responde
  `structure_not_supported`. `IDatabaseProvider` continua só com o teste de conexão.
- **Rationale**: Princípios IV e FR-007; o SQL Server não precisa de uma implementação vazia.
- **Alternatives considered**: método de leitura em `IDatabaseProvider` (obrigaria o SQL Server a
  lançar "não suportado").

## R2. Consulta de catálogo

- **Decision**: Dapper 2.1.100 sobre Npgsql, uma única instrução fixa que devolve uma linha por
  coluna legível:

```sql
SELECT n.nspname::text AS schemaname,
       c.relname::text AS objectname,
       c.relkind IN ('v', 'm') AS isview,
       a.attname::text AS columnname,
       pg_catalog.format_type(a.atttypid, a.atttypmod) AS datatype,
       a.attnum::int AS ordinal
FROM pg_catalog.pg_class c
JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
JOIN pg_catalog.pg_attribute a ON a.attrelid = c.oid AND a.attnum > 0 AND NOT a.attisdropped
WHERE c.relkind IN ('r', 'p', 'v', 'm', 'f')
  AND NOT c.relispartition
  AND n.nspname <> 'information_schema'
  AND n.nspname !~ '^pg_'
  AND pg_catalog.has_schema_privilege(n.oid, 'USAGE')
  AND pg_catalog.has_column_privilege(c.oid, a.attnum, 'SELECT')
ORDER BY 1, 2, 6
LIMIT 200001
```

- **Rationale**: FR-002 e FR-003. `has_column_privilege` cobre permissão na tabela e por coluna.
  Objeto sem nenhuma coluna legível não aparece. Os `::text` e `::int` dispensam o carregamento de
  tipos do driver, que fica desligado para não haver consultas além das fixas.
- **Alternatives considered**: `information_schema` (não lista visões materializadas e é mais lento);
  várias consultas (exigiria controlar consistência entre elas).

## R3. Condições da exceção de catálogo

- **Decision**: abrir transação, executar as instruções fixas `SET TRANSACTION READ ONLY` e
  `SET LOCAL statement_timeout = '55s'`, ler e desfazer a transação. Prazo total de 60 s
  (`CancellationTokenSource` ligado ao da requisição), conexão em até 10 s, `CommandTimeout` 55 s,
  sem pool e sem retry. Mais de 200.000 colunas resulta em `TooLarge`, sem salvar nada.
- **Registro**: o serviço grava um log estruturado por leitura com `ConnectionId`, `UserId`,
  duração, quantidade de objetos e colunas e resultado; o leitor registra o SQL em nível `Debug`.
- **Rationale**: Princípio I (4.1.0) e FR-005, FR-006, FR-017.

## R4. Resultado da leitura

- **Decision**: `200` com `status`: `Succeeded`, `CredentialsRejected`, `Unreachable`,
  `CredentialsUnreadable`, `TimedOut`, `TooLarge` ou `Failed`. Mensagens do driver não são
  repassadas.
- **Rationale**: mesmo padrão do teste de conexão da feature 002.

## R5. Armazenamento

- **Decision**: tabelas `database_objects` e `database_columns`; a data da leitura e a marca de
  desatualizada ficam em `database_connections`.
- **Rationale**: identificadores estáveis para bloquear itens e consulta direta pelas próximas
  etapas. Cache externo não se justifica.
- **Alternatives considered**: um documento `jsonb` por conexão (cada bloqueio regravaria tudo).

## R6. Mesclagem e resumo

- **Decision**: o domínio mescla por schema e nome do objeto e por nome da coluna, comparando de
  forma exata. Mantém id e bloqueio do que continua, atualiza tipo, posição e espécie, insere o novo
  liberado e remove o que sumiu. O resumo traz objetos e colunas adicionados e removidos (colunas de
  objetos novos ou removidos não são contadas à parte) e os nomes dos bloqueios descartados.
- **Rationale**: FR-011 e FR-012.

## R7. API e carregamento

- **Decision**: um `GET` devolve a estrutura inteira; a busca é feita no navegador. Bloqueios são
  alterados item a item. A primeira leitura é disparada pela tela quando não há cópia; o `GET` não
  acessa o banco externo.
- **Rationale**: para 1.000 tabelas a resposta tem poucos MB em rede local, e dispensa paginação e
  busca no servidor (SC-001, SC-002, Princípio X). A tela só desenha as colunas dos objetos
  abertos.
- **Alternatives considered**: paginação no servidor (mais código sem necessidade comprovada).

## R8. Estrutura desatualizada

- **Decision**: `DatabaseConnection.Update` marca a estrutura como desatualizada quando tipo,
  endereço, porta, banco ou usuário mudam e já houve leitura. Uma leitura bem-sucedida limpa a marca.
  Mudar só a senha, o nome ou a criptografia não marca.
- **Rationale**: FR-013.

## R9. Concorrência

- **Decision**: o banco externo é lido sem transação interna aberta. Antes de gravar, o serviço
  relê a conexão: removida responde `404`; destino alterado responde `409 structure_changed`.
  Duas atualizações simultâneas ou item removido durante um bloqueio também respondem
  `409 structure_changed`. A mesclagem só altera os campos vindos da leitura, então não desfaz um
  bloqueio feito enquanto ela rodava em itens que continuam existindo.

## R10. Testes

- Integração com o PostgreSQL já usado nos testes, criando bancos externos com permissões parciais,
  partições, visão materializada e 1.000 tabelas. A recusa para SQL Server é testada sem precisar de
  um servidor.
- **Nota**: o teste de contrato lê todos os `openapi.yaml`; ele falha desde a criação deste contrato
  até os endpoints existirem.
