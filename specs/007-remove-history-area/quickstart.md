# Quickstart: validar a remoção do Histórico

## Pré-requisitos

Instância de desenvolvimento conforme o `README.md`, com conta criada e ao menos uma conversa salva
antes da mudança.

## Verificações automatizadas

```bash
cd web && npm test && npm run lint && npm run build
dotnet build QueryAI.slnx
```

Esperado: tudo passa, sem novos avisos.

## Cenários manuais

Resultados esperados de acesso em [contracts/ui-routes.md](contracts/ui-routes.md).

1. Entrar e conferir o menu em tela larga e em 360 px: quatro itens.
2. Abrir `/historico` com sessão: "Página não encontrada".
3. Sair e abrir `/historico`: login; ao entrar, "Página não encontrada".
4. No Chat, reabrir a conversa antiga, continuar e apagar.
5. Conferir que o rodapé da barra lateral mostra a versão 0.7.0 para web e API.
6. Procurar por "Histórico" em `web/src` e no `README.md`: nenhuma menção como área do produto.
