# Data Model: Pergunta em Linguagem Natural

## Tabela `ai_models`

| Coluna | Tipo | Regras |
|---|---|---|
| `id` | uuid | PK |
| `model_id` | varchar(200) | obrigatório, único; formato `provedor/modelo` |
| `name` | varchar(200) | nome informado pelo catálogo |
| `structured_output` | boolean | o modelo oferece saída estruturada |
| `is_default` | boolean | no máximo uma linha verdadeira (índice único parcial) |
| `created_at_utc` | timestamptz | define quem assume o padrão |

No máximo 20 linhas. Havendo linhas, uma é o padrão.

## Tabela `question_records`

| Coluna | Tipo | Regras |
|---|---|---|
| `id` | uuid | PK |
| `connection_id` | uuid | sem chave estrangeira, o registro sobrevive à remoção |
| `connection_name` | varchar(80) | obrigatório |
| `user_id` | uuid null | sem chave estrangeira |
| `question` | text | 1 a 2.000 caracteres; caractere nulo vira `U+FFFD` |
| `model_id` | varchar(200) null | nulo quando recusada antes de haver modelo |
| `status` | varchar(30) | ver abaixo |
| `failure_code` | varchar(40) null | só em `Refused`, `LimitReached`, `ProviderFailed` e `InvalidResponse` |
| `sql` | text null | só em `Answered`, até 20.000 caracteres |
| `explanation` | text null | só em `Unanswerable`, até 2.000 caracteres |
| `input_tokens` | integer | padrão 0 |
| `output_tokens` | integer | padrão 0 |
| `cost` | numeric(20,10) | créditos; padrão 0 |
| `tool_rounds` | integer | padrão 0 |
| `called_provider` | boolean | verdadeiro quando a pergunta começou como `Running`; conta para limites e totais |
| `duration_ms` | bigint null | nulo enquanto `Running` |
| `created_at_utc` | timestamptz | índice |

Nunca guarda resultados, o contexto enviado ou a resposta bruta do provedor.

### Situações

```text
Refused | LimitReached                        (sem chamada à IA)
Running → Answered | Unanswerable | ProviderFailed | InvalidResponse | TimedOut | Cancelled
```

Contam para os limites e para os totais todas as perguntas iniciadas em `Running`
(`called_provider`).

| Situação | `failure_code` |
|---|---|
| `Refused` | `not_configured`, `no_model`, `model_not_listed`, `structure_never_read`, `structure_outdated`, `nothing_released`, `structure_too_large` |
| `LimitReached` | `per_minute`, `per_day` |
| `ProviderFailed` | `key_rejected`, `no_credits`, `content_blocked`, `provider_rate_limited`, `model_unavailable`, `no_compliant_provider`, `provider_error` |
| `InvalidResponse` | `incomplete_answer`, `unexpected_format` |

`structure_too_large` também pode encerrar uma pergunta já em andamento, quando as descrições não
cabem; nesse caso a situação é `Refused` e o consumo é mantido.

## Alteração em `query_records`

`question_id` uuid null, sem chave estrangeira.

## Configuração do operador

| Variável | Padrão | Regra |
|---|---|---|
| `QUERYAI_OPENROUTER_API_KEY` | vazio | sem ela a pergunta fica indisponível |
| `QUERYAI_OPENROUTER_BASE_URL` | `https://openrouter.ai/api/v1` | HTTPS, salvo com HTTP inseguro permitido; para testes |
| `QUERYAI_AI_ALLOW_DATA_COLLECTION` | `false` | `true` permite provedores que coletam ou treinam |
| `QUERYAI_AI_QUESTIONS_PER_MINUTE` | 10 | maior que zero |
| `QUERYAI_AI_QUESTIONS_PER_DAY` | 200 | maior que zero |
| `QUERYAI_AI_MAX_CONTEXT_CHARS` | 60000 | 1.000 a 500.000 |
| `QUERYAI_AI_MAX_OUTPUT_TOKENS` | 8000 | 256 a 100.000, por chamada |
| `QUERYAI_AI_MAX_TOOL_ROUNDS` | 3 | 1 a 10 |
