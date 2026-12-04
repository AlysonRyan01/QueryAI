# Revisão de segurança: Somente PostgreSQL (2026-12-04)

Revisão do próprio autor da mudança, por leitura do diff.

| Item | Resultado |
|---|---|
| Credenciais apagadas | A migration remove só linhas `kind = 'SqlServer'`, com a senha criptografada; instrução fixa, sem entrada externa |
| Logs | A migration não escreve dados de conexão; sai o evento de log do provedor removido |
| Validador, executor e leitura de catálogo do PostgreSQL | Sem alteração |
| Controle de acesso | Sem alteração |
| Vazamento de senhas | `ConnectionSecretLeakTests` mantido para PostgreSQL; **não executado nesta rodada** |
| Superfície | Saem um provedor de conexão e o pacote `Microsoft.Data.SqlClient` |

**Risco residual**: a remoção é irreversível; o guia de instalação manda fazer backup antes. O
comportamento da migration ainda não foi comprovado por execução de teste.
