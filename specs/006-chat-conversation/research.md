# Research: Chat sobre os Dados

## R1. Uma requisição por mensagem, com eventos

- **Decision**: `POST` que responde `text/event-stream`, com um evento ao fim de cada etapa. O
  cabeçalho `X-Accel-Buffering: no` impede o proxy de acumular a resposta. A tela lê com `fetch`.
- **Rationale**: um único cancelamento vale para todas as etapas, a conversa é identificada logo no
  início, e as linhas do resultado não saem do servidor para voltar pelo navegador. Entre dois
  eventos passam no máximo 60 s, abaixo dos 120 s do proxy.
- **Revisão** (2026-11-30, pedido do usuário): a tela deixou de mostrar cada etapa e passou a exibir
  a resposta inteira ao final. O servidor continua enviando os eventos.
- **Alternatives considered**: três chamadas encadeadas pela tela (o servidor teria de executar o
  SQL de novo para explicar, ou guardar linhas entre chamadas, ou confiar em linhas enviadas pelo
  navegador); uma resposta única (mudaria o contrato sem ganho para a tela, e entre o início e o
  fim poderiam passar mais que os 120 s do proxy); WebSocket (estado e configuração a mais).
- **A confirmar na implementação**: a API de eventos do ASP.NET Core 10 com as opções de JSON da
  aplicação.

## R2. Orquestração

- **Decision**: `ChatService` chama, em ordem, a geração de SQL (`QuestionService`), a execução
  (`QueryService`, com o identificador da pergunta) e o `ExplanationService`. Validação, conexão e
  conversa são conferidas antes do primeiro evento, para responderem com erro comum.
- **Rationale**: FR-004 vale por construção; registros, limites e prazos já existem.
- A operação `POST /api/connections/{id}/questions` continua na API; só o painel sai da tela.

## R3. Contexto da conversa

- **Decision**: das trocas anteriores entram as **concluídas com resultado** cujo SQL **ainda passa
  pelo validador com os bloqueios atuais**; as 10 mais recentes, até 10.000 caracteres, descartando
  as mais antigas. Vai só pergunta e SQL, como dados, nas duas fases da geração.
- **Rationale**: FR-007, FR-010 e FR-011. Um SQL antigo, ou recusado, pode citar um item hoje
  bloqueado; esse nome não pode voltar à IA. O SQL nunca é derivado de linhas de resultado, porque a
  geração não as vê.
- **Limitação**: a pergunta antiga vai como foi escrita e pode citar o que o usuário digitou.

## R4. Assunto fora do escopo

- **Decision**: no chat o esquema da resposta aceita também `off_topic`; esse desfecho, e o de
  nenhuma tabela descrita, mostram o texto fixo "Só respondo perguntas sobre os dados desta
  conexão.". O texto da IA nesses casos é descartado. `unanswerable` continua mostrando a
  explicação, e as instruções proíbem responder com conhecimento geral.
- **Rationale**: FR-006 sem depender de o modelo redigir a recusa.
- **Limitação**: o modelo classifica; pode errar a classificação.

## R5. Explicação

- **Decision**: uma chamada sem ferramentas, com pergunta, SQL, nomes das colunas e linhas, pedindo
  `{"explanation": string}` (saída estruturada quando houver). Até 50 linhas, 500 caracteres por
  célula e 20.000 no total; entram linhas inteiras, na ordem, enquanto couberem. Quando o resultado
  enviado é parcial, as instruções dizem isso, e o aviso com a contagem é montado pelo sistema.
  Texto limitado a 4.000 caracteres. Prazo próprio de 60 s, sem nova tentativa.
- Não há chamada quando a explicação está desligada, o resultado não tem linhas, a execução não
  teve sucesso ou nenhuma linha cabe.
- **Rationale**: FR-009, FR-012, FR-013; Princípios II e IX.
- **Alternatives considered**: calcular agregados no servidor e enviar só eles (não explica listas);
  enviar o resultado inteiro (proibido).

## R6. Preferência e avisos

- **Decision**: tabela de uma linha com a preferência, ligada por padrão, lida pelo servidor no
  momento de explicar. O aviso fica fixo acima do campo enquanto ligada.
- **Rationale**: FR-014 e FR-015; a tela não decide o que é enviado.

## R7. Persistência

- **Decision**: a troca é gravada antes da primeira chamada e atualizada a cada etapa; em
  cancelamento ou queda da conexão, o que já existe é gravado sem o cancelamento da requisição.
  Tabelas nunca são gravadas. Ao reabrir, "Mostrar resultado" usa a operação de consulta existente
  com o SQL salvo e o identificador da pergunta.
- **Rationale**: FR-016, FR-017 e FR-019.

## R8. Uso e limites

- **Decision**: a admissão da pergunta continua única. O consumo da explicação é somado ao registro
  da pergunta, que alimenta os totais, e gravado na troca; o total da conversa é a soma das trocas.
- **Rationale**: FR-021 sem segunda contagem.
- **Limitação**: apagar a conversa não altera os totais, que vêm dos registros.

## R9. Testes e verificação

- **Decision**: o substituto do provedor passa a responder também à explicação; os testes leem tudo
  o que seria enviado. O ponta a ponta usa o provedor falso, atravessando o proxy. SC-003, SC-004 e
  SC-005 são conferidos à mão, com modelo real e autorização do usuário.
