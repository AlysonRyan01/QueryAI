# Contract: Rotas da Aplicação Web — Conexões

Substitui a linha `/conexoes` do
[contrato da feature 001](../../001-project-foundation/contracts/ui-routes.md). Todas exigem sessão.

| Rota | Conteúdo |
|---|---|
| `/conexoes` | Lista: nome, tipo e destino; ações testar, editar e remover; botão "Nova conexão"; estado vazio |
| `/conexoes/nova` | Formulário com botões "Testar conexão" e "Salvar"; salvar não depende do teste |
| `/conexoes/:id/editar` | Formulário preenchido, com a senha vazia e obrigatória |

**Regras**

- Porta sugerida 5432 (PostgreSQL) ou 1433 (SQL Server), trocada só se o usuário não a alterou.
- "Conexão criptografada" marcada por padrão, com o texto "o certificado do servidor não é
  verificado".
- Junto ao usuário do banco: "Use um usuário com permissão somente de leitura."
- Remover pede confirmação em modal.
- `404 connection_not_found`: informa que a conexão não existe mais e leva à lista.
- Utilizável a partir de 360 px, com estados de carregamento e erro com `traceId`.

| `status` do teste | Mensagem |
|---|---|
| `Succeeded` | Conexão realizada com sucesso. |
| `CredentialsRejected` | Usuário ou senha recusados pelo banco. |
| `Unreachable` | Não foi possível alcançar o servidor em até 15 segundos. Verifique endereço, porta e rede. |
| `CredentialsUnreadable` | A senha salva não pode ser lida. Edite a conexão e informe a senha. |
| `Failed` | Não foi possível conectar. Revise o nome do banco e a opção "Conexão criptografada". |
