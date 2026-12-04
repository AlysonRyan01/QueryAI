# Contract: Rotas da Aplicação Web

Altera o [contrato da feature 001](../../001-project-foundation/contracts/ui-routes.md).

| Rota | Antes | Depois |
|---|---|---|
| `/historico` | Estado vazio (etapa futura) | Não existe; cai em `*` (página "não encontrada") |

## Menu principal

Início, Conexões, Chat, Configurações.

## Regras de navegação

Sem mudança. Para `/historico`:

| Situação | Resultado |
|---|---|
| Sem conta | `/primeiro-acesso` |
| Com conta, sem sessão | `/login?redirect=%2Fhistorico`; depois de entrar, "não encontrada" |
| Com sessão | "não encontrada", com link para o Início |
