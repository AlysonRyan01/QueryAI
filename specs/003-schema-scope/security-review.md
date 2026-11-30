# Security Review: 003-schema-scope

**Date**: 2026-11-30 · **Scope**: consultas de catálogo em bancos externos, controle de acesso e
escopo de consulta · **Gate**: constituição, "Fluxo de Desenvolvimento e Quality Gates"

**Método**: revisão manual do código da feature, testes automatizados e validação de ponta a ponta.
Não houve revisão independente.

## Corrigido durante a implementação

| # | Achado | Correção |
|---|---|---|
| 1 | Uma leitura cujo resultado era descartado (conexão alterada ou removida, gravação concorrente) ou cuja requisição era cancelada não gerava registro, contrariando o Princípio I | O registro passou a ser feito logo após a leitura e também no cancelamento, com testes |

## Condições da exceção de leitura de catálogo (Princípio I)

| Condição | Verificação |
|---|---|
| Instruções fixas no código do provedor | Três constantes em `PostgreSqlSchemaReader`; nenhum parâmetro ou texto vindo de fora |
| Sem SQL de usuário ou IA | Nenhum endpoint recebe SQL |
| Só estrutura, nunca dados | A consulta lê apenas `pg_class`, `pg_namespace` e `pg_attribute` |
| Somente leitura e timeout | Registro do servidor de teste: cada leitura enviou apenas `BEGIN`, `SET TRANSACTION READ ONLY`, `SET LOCAL statement_timeout`, a consulta de catálogo e `ROLLBACK`; prazo total de 60 s |
| Registro | Um log por leitura com conexão, usuário, duração, quantidades e resultado |
| Testes | Integração com PostgreSQL real: permissões, partições, visões, volume e falhas |

## Controles verificados

- Os 4 endpoints exigem a conta; os que alteram estado exigem o header contra CSRF.
- Bloqueios só alcançam itens da conexão informada na rota (testado com item de outra conexão).
- A senha é decifrada só para a leitura e não aparece em respostas nem nos logs dos contêineres.
- Nomes vindos do banco externo são tratados como dados e exibidos com escape pelo React.
- Mudanças de bloqueio geram evento de segurança com conexão, item e valor.
- `dotnet list package --vulnerable --include-transitive` sem achados em 2026-11-30.

## Limitações a tratar antes ou durante a execução de consultas

| Risco | Situação |
|---|---|
| Uma visão que expõe colunas bloqueadas continua consultável | Documentado na instalação. A feature de consultas deve decidir entre avisar o usuário ou propagar o bloqueio |
| Escopo por bloqueio: item novo ou renomeado entra liberado | Aceito na spec; o resumo da atualização lista os bloqueios descartados |
| Partições não são listadas, mas podem ser legíveis diretamente pelo usuário do banco | A feature de consultas deve rejeitar referência ausente da estrutura |
| Estrutura desatualizada continua guardada | A feature de consultas deve recusar conexões com a marca de desatualizada ou nunca lidas |
| Usuário de banco com permissão de escrita não é detectado | Pendente desde a feature 002; obrigatório antes de executar consultas |
| Chaves do Data Protection sem proteção no banco interno | Pendente desde a feature 002 |
