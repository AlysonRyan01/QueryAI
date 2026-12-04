# Quickstart: validar o Chat como página inicial

## Pré-requisitos

Instância conforme o `README.md`, com conta criada e ao menos uma conversa salva.

## Verificações automatizadas

```bash
cd web && npm test && npm run lint && npm run build
dotnet build QueryAI.slnx
```

Esperado: tudo passa, sem novos avisos. Sem o SDK .NET 10 local, usar o contêiner do SDK sobre uma
cópia do projeto.

## Cenários manuais

Destinos esperados em [contracts/ui-routes.md](contracts/ui-routes.md).

1. Com sessão, abrir `/`: Chat com conversa nova.
2. Conferir o menu em tela larga e em 360 px: Chat, Conexões, Configurações, com Chat destacado.
3. Sair e entrar: Chat. Sair, abrir `/conexoes` e entrar: Conexões.
4. Vindo de outra página, abrir `/` e usar "voltar" no navegador: retorna à página anterior.
5. Abrir uma conversa salva pelo endereço dela.
6. Em um endereço inexistente, usar "Voltar ao início": Chat.
7. Em uma instância sem conexão, criar a conta ou entrar: o Chat indica o que falta.
8. Rodapé da barra lateral com 0.8.0 para web e API.

Para atualizar uma instância cujo `.env` define `QUERYAI_VERSION`, mudar o valor para `0.8.0` antes
de reconstruir.
