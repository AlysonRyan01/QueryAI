# Research: Pergunta em Linguagem Natural

Fonte sobre o provedor: documentação oficial do OpenRouter (<https://openrouter.ai/docs>), lida em
2026-11-30 por uma ferramenta que resume páginas longas. Complementa
[openrouter-notes.md](./openrouter-notes.md).

## R1. Acesso ao provedor

- **Decision**: `HttpClient` próprio sobre `POST /api/v1/chat/completions`, sem SDK. Cliente sem
  redirecionamento automático e sem os logs padrão de requisição.
- **Rationale**: são duas operações (conversa e lista de modelos); um pacote não se justifica
  (Princípio X). Nenhum caminho de log pode conter a chave.
- **Alternatives considered**: SDK de terceiros ou compatível com OpenAI (dependência a mais, não
  cobre as preferências de roteamento); API `/responses` (mais nova, sem vantagem aqui).

## R2. Conversa em duas fases

- **Decision**:
  1. *Seleção*: instruções, pergunta e a lista de tabelas liberadas (nome e se é tabela ou visão),
     com a ferramenta `describe_tables`. A primeira rodada obriga o uso da ferramenta; as seguintes
     são livres. Termina quando o modelo não pede mais nada ou ao atingir 3 rodadas.
  2. *Resposta*: conversa nova, com instruções, regras do dialeto, pergunta e as colunas das tabelas
     descritas, sem ferramentas. Pede saída estruturada quando o modelo a oferece; senão, o esquema
     vai nas instruções.

  Se nenhuma tabela for descrita, o desfecho é "sem resposta" e a fase 2 não acontece.
- **Rationale**: a estrutura completa nunca é enviada (Princípios II e IX, FR-010). A documentação
  não diz se ferramentas e saída estruturada funcionam na mesma chamada, e separar elimina a
  dúvida.
- **Alternatives considered**: enviar toda a estrutura em uma chamada (proibido pelo Princípio IX);
  uma conversa única com as duas coisas (comportamento não documentado); resposta final por outra
  ferramenta (o Princípio II pede saída estruturada).

## R3. Conteúdo enviado e limites

- **Decision**: o contexto sai de `ExecutionScope`, só com tabelas e visões não bloqueadas e suas
  colunas liberadas. Nomes e tipos seguem como valores JSON, e as instruções dizem que são dados.
  A lista inicial e a soma das descrições respeitam 60.000 caracteres; se a lista não couber, a
  pergunta é recusada antes de chamar a IA; se uma descrição não couber, a pergunta falha com a
  mesma orientação. `describe_tables` aceita até 20 nomes por chamada e responde "indisponível" para
  o que não estiver liberado, sem distinguir bloqueado de inexistente.
- **Rationale**: FR-008 a FR-010; nada é cortado em silêncio.

## R4. Streaming, prazo e erros

- **Decision**: as duas fases usam `stream: true`; o leitor trata linhas `data:`, ignora
  comentários, acumula conteúdo e chamadas de ferramenta e lê `usage` no último bloco. Prazo único de
  60 s para a pergunta inteira. Nenhuma nova tentativa. Resposta acumulada limitada a 100.000
  caracteres.
- **Rationale**: sem streaming a geração continua e é cobrada após o cancelamento (Princípio VII).
  Repetir uma chamada paga não é idempotente.
- **Erros**: mensagens próprias, nunca o texto do provedor; o log guarda só o código.

| Resposta do provedor | Desfecho | Código |
|---|---|---|
| 401 | `ProviderFailed` | `key_rejected` |
| 402 | `ProviderFailed` | `no_credits` |
| 403 | `ProviderFailed` | `content_blocked` |
| 404 com `error.metadata.failed_routing_step` | `ProviderFailed` | `no_compliant_provider` |
| outro 404, 502 | `ProviderFailed` | `model_unavailable` |
| 429 | `ProviderFailed` | `provider_rate_limited` (com `Retry-After`) |
| 503 | `ProviderFailed` | `no_compliant_provider` |
| 408, 504, 524 ou prazo | `TimedOut` | — |
| outro, inclusive `error` em resposta 200 pelo código informado | `ProviderFailed` | `provider_error` |
| `finish_reason: length` | `InvalidResponse` | `incomplete_answer` |
| fora do esquema | `InvalidResponse` | `unexpected_format` |

Sem saída estruturada, um único bloco de código envolvendo toda a resposta é removido antes da
conferência; qualquer outro texto fora do JSON continua sendo formato inesperado.

## R5. Privacidade e identificação

- **Decision**: todo pedido leva `provider: {data_collection: "deny", require_parameters: true}`;
  `data_collection` só vira `"allow"` com `QUERYAI_AI_ALLOW_DATA_COLLECTION=true`. Nunca `models` (troca automática), `user`, `HTTP-Referer` ou título do aplicativo; nenhum plugin.
- **Rationale**: FR-011 e FR-012; o modelo usado é o escolhido.
- **Alternatives considered**: `zdr: true` (mais restrito que o requisito; pode virar opção depois).

## R6. Execução do SQL

- **Decision**: a operação de pergunta só devolve o SQL. A tela o mostra e chama a operação de
  consulta existente, informando o identificador da pergunta; o registro da execução guarda a ligação
  somente quando conexão e texto conferem com a pergunta respondida.
- **Rationale**: FR-003 vale por construção, o SQL aparece antes de o banco responder, o
  cancelamento de cada fase já funciona e a soma dos prazos não esbarra no proxy (120 s).
- **Alternatives considered**: uma operação que pergunta e executa (resposta mais demorada e um
  segundo caminho de execução).

## R7. Modelos

- **Decision**: catálogo por `GET /api/v1/models`, guardado em memória por 1 hora. Compatível é o
  modelo cujo `supported_parameters` contém `tools` e `tool_choice`; a presença de
  `structured_outputs` é gravada com o modelo. A lista do
  usuário fica no banco, com um padrão: o primeiro adicionado vira padrão; ao removê-lo, o mais
  antigo assume. Máximo de 20.
- **Rationale**: Princípio IV; sem Redis (X).
- **Limitação**: a lista não informa quais modelos têm provedor que atende à privacidade; isso só
  aparece na pergunta, como `no_compliant_provider`.

## R8. Uso e limites

- **Decision**: tokens e custo somam as chamadas da pergunta, como informados em `usage`. O custo é
  apresentado como "créditos do OpenRouter". Limites contados nos registros: 60 s deslizantes e dia
  do calendário em UTC; recusas anteriores à chamada não contam. Conferência e gravação do registro
  são serializadas no processo. Configuração em [data-model.md](./data-model.md).
- **Rationale**: Princípio IX e FR-018 a FR-020; a documentação não concilia a unidade do custo
  (créditos em uma página, dólar em outras).
- **Limitação**: em cancelamento ou falha antes do bloco final, o consumo não é conhecido.

## R9. Pontos confirmados com uma chave real

Verificado em 2026-11-30, com 4 chamadas autorizadas ao modelo
`nvidia/nemotron-3-ultra-550b-a55b:free`, indicado pelo usuário, enviando só nomes inventados.

1. **Confirmado**: as chamadas de ferramenta chegam em `delta.tool_calls[index]`, com `id`,
   `function.name` e fragmentos de `arguments`. Há também as chaves `reasoning` e
   `reasoning_details`, que são ignoradas. `finish_reason` se repete no bloco final.
2. **Confirmado**: `tool_choice` obrigando a função funciona com `require_parameters`.
3. **Confirmado** neste provedor: `max_completion_tokens` com `require_parameters` não o excluiu,
   embora o modelo liste apenas `max_tokens`.
4. **Confirmado com ajuste**: sem provedor que atenda, a resposta é **404**, não 503, com
   `error.metadata.failed_routing_step`. Ocorre tanto pela política de dados quanto por parâmetro
   não suportado.

### O modelo indicado e as regras

- Com `data_collection: "deny"` é recusado ("Free model training"): o provedor treina com o conteúdo
  enviado, o que contraria FR-011.
- Não declara `structured_outputs` nem `response_format`, e com `require_parameters` a fase 2 é
  recusada. O Princípio IV exige os dois recursos. Sem a exigência, ele respondeu em JSON apenas por
  seguir a instrução, sem garantia.

Na mesma data, a lista pública tinha 373 modelos com `tools`, `tool_choice` e
`structured_outputs`, 4 deles gratuitos. A lista não informa a política de dados.

**Decisão do usuário (2026-11-30)**: liberar o modelo. A constituição passou à versão 5.0.0, com a
coleta de dados como opção do operador, desligada por padrão, e saída estruturada apenas quando o
modelo a oferece.

## R10. Testes e verificação

- **Decision**: o substituto troca apenas o transporte HTTP, para que os testes de integração leiam
  exatamente o que seria enviado. Respostas gravadas no formato do streaming cobrem sucesso, erros,
  cortes e conteúdo malicioso. O teste de ponta a ponta usa um provedor falso apontado por
  `QUERYAI_OPENROUTER_BASE_URL`. SC-003, SC-004 e SC-007 são conferidos à mão com modelo real.
- **Rationale**: Princípio V; SC-001 e SC-002.
