# Quickstart / Validação: Chat sobre os Dados

Contratos: [openapi.yaml](./contracts/openapi.yaml), [events.md](./contracts/events.md),
[explanation.md](./contracts/explanation.md), [ui-routes.md](./contracts/ui-routes.md). Dados:
[data-model.md](./data-model.md).

## Pré-requisitos

Instância no ar, banco de e-commerce com estrutura lida, chave e ao menos um modelo, como na feature
005. Use somente o banco de exemplo enquanto a coleta de dados estiver permitida.

## 1. Perguntar (US1)

| Mensagem | Esperado |
|---|---|
| quais os cinco clientes com mais pedidos? | “Pensando...” e depois explicação, tabela e SQL recolhido, juntos |
| liste todos os itens de pedido | aviso de que a explicação considerou 50 linhas |
| qual a capital da França? | "Só respondo perguntas sobre os dados desta conexão." |
| apague os pagamentos | nada é alterado |

Cancelar durante cada etapa: a tela libera em até 2 s.

## 2. Conversa (US2)

Perguntar "quantos clientes há por estado?", depois "e só os de São Paulo?", "quais são os nomes
deles?", "quantos pedidos eles fizeram?", "e quanto gastaram?" e "ordene do maior para o menor"
(meta de SC-003: 4 de 5 complementos). Sair, reabrir, usar **Mostrar resultado**, apagar.

## 3. Controle (US3)

Desligar a explicação, perguntar: só tabela e SQL, e nenhuma linha enviada. Reiniciar a instância:
continua desligada. Conferir o consumo da conversa.

## 4. Referência para SC-004 e SC-005

As 10 perguntas de referência da feature 005, anotando o tempo até a resposta aparecer e se os
números citados conferem.

## 5. Registro, atualização e testes

- Cada pergunta tem um registro em `question_records`, com o consumo da explicação somado.
- `conversation_exchanges` não contém linhas de resultado; logs sem explicações nem linhas.
- Atualizar da versão anterior preserva os dados (SC-008).
- `dotnet test QueryAI.slnx` e `cd web && npm test && npm run lint && npm run build`.
