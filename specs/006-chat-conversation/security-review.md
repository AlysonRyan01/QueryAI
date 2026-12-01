# Security Review: 006-chat-conversation

**Date**: 2026-11-30 · **Scope**: envio de resultados à IA, histórico enviado, conversas salvas,
fluxo de eventos e acesso · **Gate**: constituição, "Fluxo de Desenvolvimento e Quality Gates"

**Método**: revisão manual do código pelo próprio autor da implementação, testes automatizados com
provedor substituído e validação de ponta a ponta com um provedor falso, através do proxy. **Não
houve revisão independente**, e ela é recomendada antes de publicar.

## Controles verificados

| Controle | Evidência |
|---|---|
| Linhas só saem pela explicação, com no máximo 50, 500 caracteres por célula e 20.000 no total | Testes de unidade; captura dos pedidos: 5 e 50 linhas, só `question`, `sql`, `columns` e `rows` |
| Preferência lida no servidor no momento de explicar, e mantida após reinício | Testes e ponta a ponta: nenhuma linha enviada com a explicação desligada |
| Geração do SQL sem valores de tabelas, inclusive com histórico | Captura dos pedidos de geração |
| Histórico só com perguntas e SQL de trocas concluídas que ainda passam pelo validador | Teste: item bloqueado depois sai do contexto |
| Explicações anteriores nunca reenviadas | Captura dos pedidos |
| Explicação sem ferramentas, conferida contra esquema fixo e exibida como texto | Instruções em valores não geraram chamadas nem consultas; marcação exibida como texto |
| SQL do chat executado pelo serviço de consulta, com todas as recusas | Nenhum caminho novo até o banco |
| Nenhuma linha salva; explicações só em `conversation_exchanges`; nada disso em logs | Conferência no banco interno e nos logs do contêiner |
| Mensagem de erro do banco mostrada, mas não salva | Teste de unidade |
| Cancelamento em cada etapa, pelo proxy, em menos de 2 s, com a troca gravada | Ponta a ponta: geração 0,39 s, execução 0,05 s, explicação 0,39 s |
| Operações exigem a conta; as que alteram exigem o header contra CSRF | Varredura de autorização e testes das rotas |
| Chave ausente de respostas e logs; sem coleta de dados por padrão | Ponta a ponta |

## Riscos que permanecem

| Risco | Situação |
|---|---|
| Dados do resultado vão ao provedor; com a coleta permitida, podem ser guardados e usados em treinamento | Aviso fixo na tela, opção de desligar e documentação |
| A explicação vem ligada, e o aviso não exige confirmação | Decisão da especificação |
| Explicações salvas citam valores e continuam após um bloqueio novo | Apagar a conversa remove |
| Visões liberadas podem levar valores de itens bloqueados à explicação | Bloquear a visão |
| Perguntas antigas vão no contexto como foram escritas e podem citar valores ou nomes bloqueados que o usuário digitou | Aceito; limitado a 10 trocas |
| Valores maliciosos podem distorcer o texto da explicação | Não geram ações; a tabela é a fonte confiável |
| A explicação pode estar errada, e a classificação de assunto fora do escopo é do modelo | Documentado |
| Registros mantêm pergunta, SQL e, em "sem resposta", o motivo dado pela IA na geração, mesmo após apagar a conversa | Registro obrigatório; a geração não vê linhas |
| Os nomes das colunas do resultado vão sem limite próprio | Limitados pelo banco e pelo tamanho do comando |
| Cancelar nos primeiros instantes, antes de a troca ser gravada, não deixa registro da mensagem | Nada foi enviado à IA |
| Entre dois eventos podem passar até 60 s; um proxy externo com tempo menor cortaria a resposta | O proxy da instância espera 120 s |
| Consumo desconhecido em chamadas canceladas | Usar limite de crédito na chave |
| Itens pendentes das features anteriores | Ver revisões 002 a 005 |
