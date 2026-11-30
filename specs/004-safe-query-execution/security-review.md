# Security Review: 004-safe-query-execution

**Date**: 2026-11-30 · **Scope**: validador, reescrita, execução em bancos externos, controle de
acesso, credenciais e registro · **Gate**: constituição, "Fluxo de Desenvolvimento e Quality Gates"

**Método**: revisão manual do código pelo próprio autor da implementação, testes automatizados com
casos maliciosos e validação de ponta a ponta com a imagem final. **Não houve revisão
independente**, e ela é recomendada antes de publicar ou de ligar a geração de SQL por IA.

## Corrigido durante a implementação

| # | Achado | Correção |
|---|---|---|
| 1 | `apelido.funcao` sobre uma subconsulta ou CTE chamava funções internas fora da lista permitida, como `pg_column_size`. As alcançáveis só leem o próprio valor | Esses nomes são recusados em referências qualificadas; referência a uma tabela precisa ser coluna dela |
| 2 | A mensagem de erro do banco, que pode citar valores das tabelas, era gravada no registro, contrariando FR-013 | O registro guarda mensagem apenas nas recusas |
| 3 | Um comando com caractere nulo causava erro 500 e a tentativa não era registrada | O caractere é substituído antes de gravar |
| 4 | O comando reescrito só era conferido como um único `SELECT` | O texto gerado é analisado de novo e precisa produzir a mesma árvore que foi validada |

## Camadas de proteção e evidências

| Controle | Evidência |
|---|---|
| Lista de construções, funções, tipos e operadores permitidos | Testes de aceitação, de recusa e de formas disfarçadas |
| Reescrita que só expõe colunas permitidas, mesmo sem bloqueios | Testes de reescrita; nenhum valor bloqueado em resultados (SC-002) |
| Regras de coluna bloqueada, objeto bloqueado ou fora da estrutura | Testes de unidade e de integração com PostgreSQL real |
| Usuário somente leitura conferido a cada execução | Superusuário, atributos, papéis, `CREATE` e escrita por tabela ou coluna |
| Estrutura alterada e tabelas internas do QueryAI | Testes de integração e de ponta a ponta |
| `READ ONLY`, `statement_timeout`, `search_path` restrito, `ROLLBACK` | Registro do banco externo: só instruções fixas e os comandos reescritos |
| Texto recusado não chega ao banco | Conferido no mesmo registro |
| Limites de linhas, tamanho, célula e tempo; cancelamento | Corte em 1.000 linhas; 30 s; parada em menos de 2 s através do proxy |
| Aninhamento extremo no analisador nativo | Formas de até 20.000 caracteres sem derrubar o processo |
| Acesso e credenciais | Rota exige a conta e o header contra CSRF; senha ausente de respostas e logs |
| Pacotes vulneráveis | `dotnet list package --vulnerable --include-transitive` e `npm audit` sem achados |

## Riscos que permanecem

| Risco | Situação |
|---|---|
| Visões liberadas expõem itens bloqueados e executam o que estiver definido nelas, inclusive funções com efeitos fora da transação (por exemplo, `dblink`) | Aviso na tela e na instalação. Bloquear a visão |
| Tabela mãe com herança expõe linhas de uma filha bloqueada | Documentado na instalação |
| Tabelas internas só são reconhecidas no schema `public`, e uma visão sobre elas não é detectada | Aceito no MVP |
| Estrutura pode mudar entre a conferência e a execução | Janela curta; a reescrita continua limitando as colunas pelo nome |
| A lista de funções chamáveis como campo foi levantada no PostgreSQL 17 | Revisar ao suportar outra versão |
| Só o PostgreSQL 17 foi testado; o analisador usa a gramática do 18, e bancos sem UTF-8 não foram testados | Validar antes de declarar suporte |
| O analisador é código nativo de terceiros dentro do processo da API, sem auditoria da cadeia de fornecimento | Entrada limitada a 20.000 caracteres e usuário autenticado |
| Sem limite de consultas simultâneas nem de disco temporário no banco externo | Limitado pelo tempo de 30 s |
| Cancelamento pedido nos primeiros milissegundos, enquanto o banco prepara a consulta, é descartado pelo PostgreSQL, e ela segue até o limite de 30 s, contrariando SC-003 nesse intervalo | Observado nos testes em 2026-11-30. Possível correção: `client_connection_check_interval` na sessão |
| Uma linha muito larga pode ocupar dezenas de MB antes do corte de 5 MB | Aceito no MVP |
| Falha inesperada dentro do validador responde erro sem registrar a tentativa | Não observada nos testes |
| O texto do comando é gravado e aparece no log | Documentado na instalação |
| Chaves do Data Protection sem proteção no banco interno; TLS sem verificação de certificado | Pendentes desde a feature 002 |
