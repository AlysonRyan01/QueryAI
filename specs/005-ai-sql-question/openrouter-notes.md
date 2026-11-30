# Notas sobre o OpenRouter (insumo para o plano)

**Consulta em**: 2026-11-30, na documentação oficial (<https://openrouter.ai/docs>). A leitura foi
parcial e resumida por uma ferramenta; confirmar no plano antes de implementar.

## Chamada

- Base `https://openrouter.ai/api/v1`, cabeçalho `Authorization: Bearer <chave>`.
- `POST /chat/completions` com `messages` e `model`. O guia inicial destaca também `/responses`.
- `max_tokens` está obsoleto; usar `max_completion_tokens`.
- `HTTP-Referer` e `X-OpenRouter-Title` são opcionais e servem para exibir o aplicativo
  publicamente: **não enviar** (FR-012).

## Privacidade

- Por padrão o OpenRouter não guarda prompts nem respostas; metadados da requisição são guardados.
  Há triagem de conteúdo ilegal em todo o tráfego.
- No objeto `provider`: `data_collection: "deny"` (padrão é `allow`) e `zdr: true` (retenção zero).

## Modelos

- Identificador `provedor/modelo`; lista em `GET /models`, filtrável por `supported_parameters`.
- Formato fixo: `response_format` com `type: "json_schema"` e `strict`. O suporte varia por
  provedor; `provider.require_parameters: true` evita rotear para quem ignora o parâmetro.
- A lista `models` faz troca automática de modelo; evitar, pois o modelo usado deve ser o escolhido.
- Modelos `:free`: 20 por minuto e 50 por dia com menos de 10 créditos comprados; 1.000 por dia a
  partir disso.

## Erros

- Corpo `{"error": {"code", "message", "metadata"}}`; `metadata.error_type` traz o tipo.
- 401 chave, 402 créditos, 403 moderação ou restrição, 408 e 524 tempo, 429 limite (com
  `Retry-After`), 502 modelo fora, 503 nenhum provedor atende às exigências.
- Pode haver erro com HTTP 200: `error` no corpo ou em `choices[0].error`.

## Cancelamento e custo

- Abortar a conexão só interrompe o processamento em chamadas com streaming e provedores
  compatíveis; sem streaming, a geração continua e é cobrada. Relevante para o Princípio VII.
- `usage` traz `prompt_tokens`, `completion_tokens`, `total_tokens` e `cost`; `model` informa o
  modelo que atendeu.
- `GET /key` mostra limite e uso da chave.

## Não verificado

Tabela de retenção por provedor e páginas de autenticação e de créditos. Uma segunda leitura, no
planejamento, cobriu uso de ferramentas e a lista de modelos; o que continua em aberto está em R9 de
[research.md](./research.md).
