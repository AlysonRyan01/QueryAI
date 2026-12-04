# Research: Somente PostgreSQL

## Alcance no código

- **Decision**: remover tudo que é específico de SQL Server e manter `DatabaseKind` (só
  `PostgreSql`), o campo `kind` na API, a coluna no banco e as interfaces de provedor.
- **Rationale**: o Princípio IV exige que novos bancos entrem por abstrações. Manter o contrato evita
  mudar API e esquema além do necessário.
- **Alternatives considered**: eliminar `DatabaseKind`, o campo e a coluna. Daria menos código, mas
  muda API, esquema e todos os serviços que escolhem o provedor. Pode ser avaliado numa etapa de
  simplificação.

## Tipo recusado

- **Decision**: confiar na leitura do valor do enum; `"SqlServer"` vira erro 400.
- **Rationale**: deixa de ser um valor conhecido, sem regra nova.
- **A verificar**: um teste de integração confirma o status e o formato `ProblemDetails`.

## Conexões existentes

- **Decision**: migration do EF Core, criada pela ferramenta, com uma instrução que apaga de
  `database_connections` as linhas `kind = 'SqlServer'`. Sem caminho de volta.
- **Rationale**: roda uma vez, na inicialização, antes de a aplicação ler as conexões; sem isso a
  listagem falharia ao ler um tipo desconhecido. Estrutura vinculada sai por cascata; registros e
  auditoria não dependem da linha.
- **Alternatives considered**: tarefa de inicialização própria (mais código para algo que a migration
  já garante); exigir remoção manual antes de atualizar (a aplicação falharia se esquecida).
- **Nota**: a instrução é inserida no arquivo gerado, em `Persistence/Migrations/`.

## Testes do "tipo sem suporte"

- **Decision**: os ramos "banco sem suporte" continuam; os testes que usavam uma conexão SQL Server
  para alcançá-los passam a montar o serviço sem o provedor correspondente, ou são removidos quando o
  cenário deixa de existir (trocar o tipo de uma conexão).

## Executar os testes sem SDK .NET 10 local

- **Decision**: contêiner do SDK sobre uma cópia do projeto, ligado numa rede própria a um PostgreSQL
  descartável, informado por `QUERYAI_TEST_POSTGRES`.
- **Rationale**: não usa o banco da instância nem escreve `bin/obj` no repositório.

## Constituição

- **Decision**: emenda 6.0.0 por `/speckit-constitution`: PostgreSQL é o único banco suportado e sai a
  permissão de manter o cadastro SQL Server.
- **Rationale**: redefine regra de um princípio, o que a governança classifica como MAJOR.

## O que não muda

- `InvariantGlobalization` continua `false`; rever isso não faz parte deste pedido.
- Specs 001 a 008 e migrations anteriores permanecem como histórico.

## Versão

- **Decision**: 0.9.0, uma versão menor por feature.
