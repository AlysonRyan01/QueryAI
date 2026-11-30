# Contract: Rotas da Aplicação Web — Estrutura

| Rota | Acesso | Conteúdo |
|---|---|---|
| `/conexoes/:id/estrutura` | autenticado | Estrutura agrupada por schema, busca, bloqueios, data da leitura e botão "Atualizar" |

**Regras**

- Na lista de conexões, o link "Estrutura" aparece só nas conexões PostgreSQL.
- Sem cópia guardada, a tela inicia a leitura uma única vez. Em caso de falha mostra o motivo e
  "Tentar novamente".
- Cada tabela ou visão começa fechada; abrir mostra colunas e tipos.
- Cada item tem a caixa "Bloquear". Com a tabela bloqueada, as colunas aparecem como não
  consultáveis e suas caixas ficam desabilitadas, preservando a marca individual.
- Busca sem diferenciar maiúsculas de minúsculas, em schema, objeto e coluna; quando a
  correspondência é uma coluna, o objeto aparece aberto com as colunas encontradas.
- Estrutura desatualizada: aviso pedindo atualização.
- Falha na atualização mantém a cópia na tela.
- Após atualizar: resumo com itens adicionados e removidos e a lista de bloqueios descartados.
- Sem itens legíveis: mensagem lembrando de conferir as permissões do usuário da conexão.
- `connection_not_found`: informa que a conexão não existe mais e leva à lista.
  `structure_changed` e `structure_item_not_found`: informa e recarrega a estrutura.
- Utilizável a partir de 360 px.

| `status` | Mensagem |
|---|---|
| `Succeeded` | Estrutura atualizada. |
| `CredentialsRejected` | Usuário ou senha recusados pelo banco. |
| `Unreachable` | Não foi possível alcançar o servidor. Verifique endereço, porta e rede. |
| `CredentialsUnreadable` | A senha salva não pode ser lida. Edite a conexão e informe a senha. |
| `TimedOut` | A leitura passou de 60 segundos e foi interrompida. |
| `TooLarge` | O banco é grande demais para ser lido: mais de 200.000 colunas. |
| `Failed` | Não foi possível ler a estrutura. Revise os dados da conexão. |
