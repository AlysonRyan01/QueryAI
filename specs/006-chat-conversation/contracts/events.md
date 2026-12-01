# Contrato: eventos de uma mensagem do chat

Resposta `200 text/event-stream` com `X-Accel-Buffering: no`. Cada evento tem `event` e `data` em
JSON, nesta ordem. Os que não se aplicam são omitidos; `done` encerra toda resposta não cancelada.

| Evento | Quando | Dados |
|---|---|---|
| `started` | troca gravada | `conversationId`, `exchangeId`, `title` |
| `statement` | geração concluída | `status`, `code`, `message`, `sql`, `questionId`, `model`, `retryAtUtc` |
| `result` | execução concluída | o resultado da operação de consulta, como na feature 004 |
| `explanation` | etapa de explicação concluída | `status`, `text`, `rowsExplained`, `partial`, `message` |
| `done` | fim | `status`, `inputTokens`, `outputTokens`, `cost` |
| `failed` | erro inesperado no meio | `code`, `message` |

- `statement.status` é o da pergunta; só `Answered` leva a `result`.
- `explanation` vem depois de todo `result` com sucesso, inclusive quando desligada ou sem linhas.
- `done.status` é a situação final da troca.
- A tela guarda os eventos e mostra a resposta quando o fluxo termina.
- Fluxo que termina sem `done` nem `failed` é tratado pela tela como interrompido.
- Abortar a requisição cancela a etapa em curso.
