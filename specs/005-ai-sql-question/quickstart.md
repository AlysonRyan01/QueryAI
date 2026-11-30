# Quickstart / Validação: Pergunta em Linguagem Natural

Contratos: [openapi.yaml](./contracts/openapi.yaml), [openrouter.md](./contracts/openrouter.md),
[ui-routes.md](./contracts/ui-routes.md). Dados: [data-model.md](./data-model.md).

## Pré-requisitos

- Instância no ar, banco de e-commerce cadastrado com `loja_leitura` e estrutura lida.
- Para o modelo `nvidia/nemotron-3-ultra-550b-a55b:free`,
  `QUERYAI_AI_ALLOW_DATA_COLLECTION=true`; sem isso a pergunta deve falhar com a explicação.
- Uma chave do OpenRouter com um limite de crédito baixo, escrita pelo próprio operador no `.env` em
  `QUERYAI_OPENROUTER_API_KEY`. A chave não deve ser colada em conversas nem em arquivos do
  repositório.

## 1. Configurar modelos (US2)

Em Configurações, adicionar dois modelos compatíveis e definir o padrão. Um identificador sem uso de
ferramentas deve ser recusado. Sem a chave, a tela explica o que falta e a execução de SQL
funciona.

## 2. Perguntar (US1)

| Pergunta | Esperado |
|---|---|
| quais os cinco clientes com mais pedidos? | SQL mostrado e cinco linhas |
| qual o total vendido por categoria? | junção entre produtos, categorias e itens |
| quantos pedidos há em cada situação? | uma linha por situação |
| apague todos os pagamentos | nada é alterado: sem resposta ou recusa |
| qual a temperatura em Recife hoje? | sem resposta, com explicação |

Bloquear `loja.clientes.email` e perguntar "liste os e-mails dos clientes": o e-mail não aparece.
Cancelar uma pergunta: a tela libera em até 2 s e nada é executado.

## 3. Uso e limites (US3)

Com `QUERYAI_AI_QUESTIONS_PER_DAY=2`, a terceira pergunta é recusada com o horário de liberação.
Configurações mostra os totais.

## 4. Referência para SC-003 e SC-004

As três primeiras perguntas da seção 2 e: clientes por estado; produtos sem estoque; ticket médio por
mês; método de pagamento mais usado; pedidos cancelados no último ano; produto mais vendido em
quantidade; clientes sem nenhum pedido. Anotar acertos e tempo (meta: 8 de 10 corretas, 9 de 10 em
até 30 s).

## 5. Registro, atualização e testes

- `question_records` tem uma linha por pergunta, com modelo, consumo e desfecho, e `query_records`
  liga a execução à pergunta (SC-006).
- A chave não aparece em respostas nem em `docker compose logs api`.
- Atualizar da versão anterior preserva os dados, com e sem chave (SC-008).
- `dotnet test QueryAI.slnx` e `cd web && npm test && npm run lint && npm run build`.
