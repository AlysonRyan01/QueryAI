# Research: Conexões com Bancos de Dados (002-database-connections)

Decisões técnicas da Fase 0, já no escopo do MVP.

## R1. Abstração de provedor de banco

- **Decision**: `Application` define `IDatabaseProvider` (um por `DatabaseKind`) com a operação de
  testar o acesso. `Infrastructure/Databases` implementa `PostgreSqlDatabaseProvider` e
  `SqlServerDatabaseProvider`. O serviço recebe `IEnumerable<IDatabaseProvider>` e escolhe pelo
  tipo.
- **Rationale**: Princípio IV. Introspecção, dialeto e validação entram na mesma abstração quando
  houver consultas.
- **Alternatives considered**: `switch` por tipo no serviço (vaza dialeto para a Application).

## R2. Bibliotecas

- **Decision**: Npgsql 10 (já presente), `Microsoft.Data.SqlClient` 7.1.2 e, nos testes,
  `Testcontainers.MsSql` 4.17.0. Dapper entra junto com a primeira consulta.
- **Rationale**: a 8.0.0 do SqlClient saiu em 2026-11-26 e muda comportamentos de conexão
  ([notas da 8.0.0-preview1](https://github.com/dotnet/SqlClient/releases/tag/v8.0.0-preview1)).
- **Alternatives considered**: SqlClient 8.0.0 (recente demais).

## R3. Globalização

- **Decision**: `InvariantGlobalization` passa a `false` em `Directory.Build.props`; a imagem
  `aspnet:10.0` já inclui ICU.
- **Rationale**: o SqlClient não funciona em modo invariante. Os testes com SQL Server e o
  quickstart com a imagem final comprovam.

## R4. Criptografia das senhas

- **Decision**: AES-256-GCM com a chave de `QUERYAI_ENCRYPTION_KEY` (32 bytes em Base64). Valor
  guardado: versão, nonce aleatório, tag e texto cifrado, com o id da conexão como dado autenticado
  adicional. Falha ao decifrar no teste resulta em "credenciais ilegíveis".
- **Rationale**: FR-009 a FR-011 e Princípio VI.
- **Alternatives considered**: ASP.NET Data Protection (chaves no próprio banco); `pgcrypto` (chave
  trafegaria em SQL).

## R5. Configuração da chave

- **Decision**: `CredentialEncryptionSettings` com validador e `ValidateOnStart()`; valor ausente,
  de exemplo, fora de Base64 ou diferente de 32 bytes impede a inicialização. O compose usa
  `${QUERYAI_ENCRYPTION_KEY:?...}`. Instalações existentes definem a variável antes de atualizar.
- **Alternatives considered**: gerar a chave automaticamente (o operador perderia o controle).

## R6. Teste de conexão

- **Decision**: o teste apenas abre e fecha a conexão; nenhuma consulta é enviada. Prazo total de
  14 s (`CancellationTokenSource` ligado ao da requisição mais `WaitAsync`), timeout de conexão do
  driver de 10 s, sem pool e sem retry. A resposta é sempre `200` com a categoria.
- **PostgreSQL**: `NpgsqlDataSource` criado e descartado a cada teste (não fica em cache com a
  senha), carregamento de tipos desligado no `NpgsqlDataSourceBuilder` (sem consulta de tipos ao abrir),
  `Pooling=false`, `GssEncryptionMode.Disable`.
- **SQL Server**: `Pooling=false`, `ConnectRetryCount=0`, `PersistSecurityInfo=false`, destino
  `tcp:{host},{port}`.
- **Rationale**: SC-002 e Princípio I (nada é executado no banco externo).

## R7. Criptografia do tráfego

- **Decision**: PostgreSQL `SslMode.Require` ou `Disable`; SQL Server `Encrypt=Mandatory` ou
  `Optional`, sempre com `TrustServerCertificate=true`. Opção marcada por padrão no formulário. O
  SQL Server pode impor criptografia mesmo com a opção desligada.
- **Rationale**: esclarecimento da spec.

## R8. Categorias de falha

| Categoria | PostgreSQL | SQL Server |
|---|---|---|
| `CredentialsRejected` | `28P01` | 18456 sem 4060, 18452, 18470 |
| `Unreachable` | erro de socket, nome não resolvido, prazo esgotado | erro de rede, -2, prazo esgotado |
| `CredentialsUnreadable` | senha guardada ilegível (não conecta) | idem |
| `Failed` | demais, inclusive banco inexistente e criptografia | idem |

A API devolve só a categoria. Os códigos são confirmados pelos testes com servidores reais.

## R9. Senha, endereço e segredos

- A senha é obrigatória em criação, edição e teste de rascunho; o teste da conexão salva usa a
  senha guardada contra o destino guardado.
- Endereço: 1 a 253 caracteres entre letras, dígitos, `.`, `-`, `_` e `:`, sem começar por `-`
  (impede sockets Unix, listas de hosts e instâncias nomeadas).
- A senha é passada ao provedor como parâmetro separado; exceções de driver não são registradas
  inteiras, só tipo e código.

## R10. Testes

- Integração com PostgreSQL (contêiner existente) e SQL Server
  (`mcr.microsoft.com/mssql/server:2022-latest`, sob demanda; `QUERYAI_TEST_SQLSERVER` para usar um
  externo). A imagem é só amd64 e usa cerca de 2 GB de RAM.

## Adiado para a feature de consultas

- Leitura da estrutura e escopo autorizado, exigidos pelos Princípios I e II antes de executar.
- Garantia de credencial somente leitura (Princípio I).
- Esclarecer na constituição como as consultas de catálogo se relacionam com o pipeline de
  validação.
- Bancos de exemplo no compose de desenvolvimento.
