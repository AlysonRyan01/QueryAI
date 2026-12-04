# Contract: Rotas da Aplicação Web

Altera o [contrato da feature 001](../../001-project-foundation/contracts/ui-routes.md), já alterado
pela [feature 007](../../007-remove-history-area/contracts/ui-routes.md).

| Rota | Antes | Depois |
|---|---|---|
| `/` | Início (estado vazio) | Redireciona para `/chat`, sem criar entrada no histórico do navegador |
| `/chat/:id?` | Chat | Sem mudança |

## Menu principal

Chat, Conexões, Configurações, nessa ordem, com a área atual destacada.

## Regras de navegação

| Situação | Resultado |
|---|---|
| Sem conta, `/` | `/primeiro-acesso` |
| Com conta, sem sessão, `/` | `/login?redirect=%2F`; depois de entrar, `/chat` |
| Login sem página pedida, ou com destino externo | `/chat` |
| Login com página pedida | a página pedida |
| Conta criada ou senha trocada | `/chat` |
| Com sessão, `/login` ou `/primeiro-acesso` | `/chat` |
| "Voltar ao início" na página "não encontrada" | `/chat` |
