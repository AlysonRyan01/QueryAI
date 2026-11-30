# Security Review: 005-ai-sql-question

**Date**: 2026-11-30 · **Scope**: chave do provedor, conteúdo enviado, resposta do modelo, acesso,
custos e registro · **Gate**: constituição, "Fluxo de Desenvolvimento e Quality Gates"

**Método**: revisão manual do código pelo próprio autor da implementação, testes automatizados com
provedor substituído e validação de ponta a ponta com um provedor falso. **Não houve revisão
independente**, e ela é recomendada antes de publicar.

## Corrigido durante a implementação

| # | Achado | Correção |
|---|---|---|
| 1 | O .NET acrescentava o cabeçalho `traceparent`, um identificador de rastreamento, às chamadas ao provedor, contra FR-012. Os testes não viam porque substituíam o transporte | Propagação desligada no cliente; teste com o transporte real |
| 2 | Um índice não inteiro em uma chamada de ferramenta causava erro 500 | Tratado como formato inesperado |
| 3 | O `.dockerignore` excluía apenas o `.env` da raiz do contexto de construção | Todos os arquivos `.env` são excluídos |

## Controles verificados

| Controle | Evidência |
|---|---|
| Chave só no cabeçalho de autorização; sem log de requisição e sem redirecionamento | Ausente de respostas, registros e logs nos testes e no contêiner |
| Endereço do provedor em HTTPS, salvo com HTTP inseguro permitido; sem usuário na URL | Testes de configuração |
| Só pergunta, instruções e nomes, tipos e espécie de itens liberados são enviados | Captura de todos os pedidos: sem dados, itens bloqueados, endereço, usuário, banco, senha, conta ou identificador da conexão |
| Provedores sem coleta de dados por padrão; relaxar só pelo operador, com aviso na tela | `data_collection` conferido nos dois modos |
| Resposta conferida contra esquema fixo; ferramenta única com argumentos validados | Testes de formatos inválidos, com e sem saída estruturada |
| SQL da IA só executa pela operação existente, com as mesmas recusas | Coleção de respostas hostis; nada alterado no banco (SC-002) |
| Texto da IA exibido sem interpretação | Teste com marcação HTML na explicação |
| Limites de tamanho da resposta e do fluxo, 60 s e sem nova tentativa | Testes do cliente |
| Operações exigem a conta; as que alteram exigem o header contra CSRF | Varredura de autorização e testes das rotas |
| Limites por minuto e dia conferidos antes da chamada, com perguntas simultâneas | Teste de integração |
| Cancelamento interrompe a chamada através do proxy e nada é executado | Ponta a ponta: provedor falso desconectado em 0,4 s |

## Riscos que permanecem

| Risco | Situação |
|---|---|
| Com `QUERYAI_AI_ALLOW_DATA_COLLECTION=true`, perguntas e nomes podem ser guardados e usados em treinamento | Desligado por padrão, avisado e documentado |
| A política de dados é a declarada pelos provedores ao OpenRouter | Não há como verificar |
| O texto da pergunta vai como escrito e é gravado no banco interno | Avisado na tela e na instalação |
| Nomes de tabelas, colunas e visões podem ser sensíveis; uma visão liberada leva os nomes das suas colunas, mesmo que derivem de itens bloqueados | Bloquear o que não deve ser enviado |
| Nomes maliciosos podem influenciar o SQL (injeção de instruções) | O efeito fica limitado a leituras do escopo liberado, com 30 s e limite de linhas; o resultado não volta à IA |
| O SQL gerado executa sem confirmação e pode estar errado | Mostrado ao usuário; documentado |
| Consumo desconhecido em perguntas canceladas ou interrompidas; provedores podem cobrar o que continuarem gerando | Totais podem ficar abaixo do cobrado. Usar limite de crédito na chave |
| Os limites são serializados por processo; várias réplicas da API poderiam passar do limite por pouco | Aceito no MVP |
| Recusas anteriores à chamada são registradas sem limite | Conta única; aceito |
| `QUERYAI_OPENROUTER_BASE_URL` envia a chave ao endereço configurado | Só o operador altera; para testes |
| Formato do provedor confirmado com um único modelo, em poucas chamadas | Validar outros modelos antes de recomendá-los |
| Itens pendentes das features anteriores: visões e herança expõem itens bloqueados, cancelamento perdido nos primeiros milissegundos, chaves do Data Protection sem proteção, TLS sem verificação de certificado | Ver revisões 002 a 004 |
