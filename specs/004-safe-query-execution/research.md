# Research: Execução Segura de Consultas (004-safe-query-execution)

## R1. Analisador de SQL

- **Decision**: `pgsqlparser` 2.1.0 (MIT), que embute o `libpg_query` 18.1.0, o analisador do
  próprio PostgreSQL (18.6), com bibliotecas nativas para Linux x64 e arm64. Traz
  `Google.Protobuf` 3.36.2. A API documentada permite percorrer a árvore, substituir nós e gerar o
  SQL de volta.
- **Rationale**: Princípio I exige análise por árvore específica do dialeto; usar a gramática do
  servidor evita divergência entre o que é validado e o que é executado.
- **Alternatives considered**: `Npgquery` 1.2.0 (mesma base, adoção menor e licença em arquivo);
  analisadores reescritos em C# ou gramática ANTLR (risco de interpretar diferente do servidor);
  expressões regulares (proibidas).
- **Verificação** (2026-11-30, com autorização do usuário): os testes de
  `ParserBehaviorTests` confirmaram que o percurso alcança tabelas em subconsultas, CTEs, junções,
  conjuntos, janelas e filtros, que a substituição de tabelas e a geração do SQL preservam o
  significado e que a biblioteca nativa carrega no contêiner do SDK. A carga na imagem final é
  conferida no roteiro de validação.
- **Nota**: o analisador é mais novo que o PostgreSQL 17; sintaxe exclusiva da versão 18 passaria na
  validação e seria recusada pelo servidor.

## R2. Duas camadas de proteção

- **Decision**: (1) um validador que só aceita o que está numa lista de construções permitidas e
  explica as recusas; (2) uma reescrita que troca cada tabela ou visão por uma subconsulta contendo
  apenas as colunas permitidas:

  `FROM loja.clientes c` → `FROM (SELECT id, nome FROM loja.clientes) AS c`

- **Rationale**: colunas bloqueadas ou desconhecidas deixam de existir para a consulta. Mesmo que o
  validador deixe passar uma forma inesperada (linha inteira, `NATURAL JOIN`, notação de atributo
  que vira chamada de função), o banco não tem como devolver o dado (SC-002).
- **Alternatives considered**: só validação com resolução completa de nomes (grande e frágil);
  só reescrita (não cumpre a recusa explicada de FR-007 e FR-011).
- **Regras da reescrita**: sempre aplicada, mesmo sem bloqueios, o que também exclui colunas criadas
  depois da leitura; `ONLY` é preservado; sem apelido, usa o nome da tabela.

## R3. Construções aceitas

- **Decision**: exatamente um `SELECT` (inclui `WITH`, `UNION`, `INTERSECT`, `EXCEPT`, `VALUES`,
  subconsultas, junções, agrupamentos e janelas). Qualquer tipo de nó fora da lista permitida é
  recusado.
- **Recusados explicitamente**: outros comandos; mais de um comando; `INTO`; cláusulas de bloqueio;
  parâmetros (`$1`); CTE que não seja leitura; funções no `FROM`; `TABLESAMPLE`; tabela sem schema
  que não seja uma CTE visível; nome com banco (`banco.schema.tabela`); lista de apelidos de colunas
  em tabela (`t AS x(a, b)`), porque a posição mudaria na reescrita; referência
  `schema.tabela.coluna` (usar apelido); dois itens com o mesmo apelido; operador ou tipo de schema
  diferente de `pg_catalog`; tipos fora da lista permitida, inclusive os `reg*`.
- **Funções**: lista permitida de agregação, janela, texto, números, datas, conversão e JSON de
  leitura; só sem schema ou com `pg_catalog`.

## R4. Colunas bloqueadas (mensagens)

Para cada tabela referenciada com coluna bloqueada, o validador recusa com `item_blocked`:
referência cujo nome é o da coluna bloqueada, salvo quando qualificada por apelido de outra tabela
que a possui; `*` sem qualificação em qualquer ponto da consulta; `apelido.*` da tabela restrita;
referência à linha inteira; `NATURAL JOIN` com a tabela; e `USING` com o nome bloqueado. A regra é
conservadora: pode recusar uma consulta legítima, e a mensagem orienta a qualificar ou listar as
colunas. Tabela ou visão bloqueada é recusada em qualquer uso.

O banco também aceita chamar uma função de um argumento como se fosse um campo
(`apelido.funcao`) quando o apelido é de uma subconsulta. Uma referência qualificada a uma tabela
precisa ser uma coluna dela, e os nomes das funções internas alcançáveis por essa forma que não
estão na lista permitida são recusados.

## R5. Sessão de execução

- **Decision**: uma transação por execução, com instruções fixas `SET TRANSACTION READ ONLY`,
  `SET LOCAL statement_timeout = '30s'`, `SET LOCAL search_path = pg_catalog` e
  `SET LOCAL standard_conforming_strings = on`; sempre desfeita. Conexão sem pool, até 10 s para
  conectar, prazo total de 45 s.
- **Rationale**: com o `search_path` restrito, funções e operadores sem schema só resolvem para os do
  próprio banco, e uma função de usuário com nome permitido não é chamada. A última instrução garante
  que o banco leia os textos como o analisador leu.

## R6. Verificações no banco antes de executar

Instruções fixas de catálogo, na mesma transação (exceção do Princípio I), registradas no log:

1. **Usuário somente leitura** (FR-009): recusa superusuário; permissão de criar bancos ou papéis;
   participação em `pg_write_all_data`, `pg_write_server_files` ou `pg_execute_server_program`;
   `CREATE` no banco ou em schema de usuário; `INSERT`, `UPDATE`, `DELETE` ou `TRUNCATE` em qualquer
   tabela ou visão, inclusive por coluna. Permissão de objetos temporários não conta.
2. **Estrutura atual** (FR-008): para os itens usados, compara espécie, colunas e tipos legíveis com
   a cópia guardada; diferença gera `structure_changed`. Os nomes são enviados como parâmetros.
3. **Tabelas internas** (FR-010): se o banco contém `__ef_migrations_history`,
   `data_protection_keys` e `database_connections` no schema `public`, recusa referências às tabelas
   do QueryAI com `internal_table`. Visões criadas por alguém sobre essas tabelas não são
   detectadas; limitação registrada.

## R7. Execução e limites do resultado

- **Decision**: Dapper para as instruções fixas e `NpgsqlCommand` direto para o comando do usuário,
  porque o Dapper não permite pedir todos os valores como texto (`AllResultTypesAreUnknown`); leitura
  sequencial. Para em 1.000 linhas, em 5 MB de texto ou no
  fim; células acima de 10.000 caracteres são encurtadas sem carregar o valor inteiro. Ao parar antes
  do fim, a consulta é cancelada no banco. O resultado informa se foi cortado.
- **Rationale**: FR-005 e SC-005; nenhum tipo exige tratamento próprio.

## R8. Cancelamento

- **Decision**: a tela aborta a requisição; o proxy encerra a conexão com a API; o
  `CancellationToken` chega ao driver, que cancela no banco. O registro é concluído mesmo com a
  requisição cancelada.
- **Rationale**: Princípio VII e FR-012, sem endpoint nem estado extra. Medido no teste de ponta a
  ponta (SC-003).

## R9. Registro

- **Decision**: linha em `query_records` gravada **antes** de conectar, com situação `Running`, e
  atualizada ao final; também um log estruturado sem dados de resultado e métricas pelo `Meter`
  `QueryAI.Queries` (duração, recusas, tempos esgotados), sem exportador nesta etapa.
- **Rationale**: Princípios I e VIII; uma queda no meio não apaga a tentativa.

## R10. Resposta

`200` com `status`: `Succeeded`, `Rejected`, `Failed`, `TimedOut`, `CredentialsRejected`,
`Unreachable` ou `CredentialsUnreadable`. Recusas trazem código, mensagem e item. Em `Failed`, a
mensagem do banco sobre a consulta é repassada (só a mensagem principal, sem detalhes da conexão).
Como ela pode citar valores das tabelas, não é gravada no registro nem no log.

## R11. Aviso sobre visões

Calculado na tela a partir da estrutura já carregada: há item bloqueado e há visão liberada.

## R12. Testes

Projeto novo `tests/QueryAI.Infrastructure.Tests` para o validador e a reescrita, sem banco, com a
coleção de tentativas maliciosas (SC-001). Integração com PostgreSQL real para execução, escopo,
permissões, limites, tempo esgotado, cancelamento e registro.
