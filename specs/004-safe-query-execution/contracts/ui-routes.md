# Contract: Rotas da Aplicação Web — Consultas

| Rota | Acesso | Conteúdo |
|---|---|---|
| `/conexoes/:id/consulta` | autenticado | Campo de SQL, "Executar", "Cancelar" e resultado |

**Regras**

- Na lista de conexões, o link "Consultar" aparece só nas conexões PostgreSQL.
- "Executar" também com Ctrl+Enter; desabilitado com o campo vazio ou durante a execução, quando
  "Cancelar" fica disponível. Sair da tela cancela a execução.
- O texto digitado permanece na tela após recusas, falhas e cancelamento.
- Resultado: quantidade de linhas, duração, aviso quando cortado e tabela com rolagem própria.
  Nulos aparecem como `NULL` esmaecido; texto vazio fica vazio; células encurtadas terminam em `…`.
  Sem linhas: colunas e "Nenhuma linha encontrada."
- "Comando executado" em área recolhida.
- Recusa: mensagem, item envolvido e, nos casos de estrutura, link para a tela de estrutura; em
  `user_can_write`, orientação para trocar o usuário da conexão.
- Aviso de visões nesta tela e na de estrutura: "Visões liberadas podem expor itens bloqueados:"
  seguido dos nomes.
- Mensagens em português; utilizável a partir de 360 px.

| `status` | Mensagem |
|---|---|
| `CredentialsRejected` | Usuário ou senha recusados pelo banco. |
| `Unreachable` | Não foi possível alcançar o servidor. Verifique endereço, porta e rede. |
| `CredentialsUnreadable` | A senha salva não pode ser lida. Edite a conexão e informe a senha. |
| `TimedOut` | A consulta passou de 30 segundos e foi interrompida. |
| `Failed` | O banco não conseguiu executar a consulta: *mensagem do banco* |
