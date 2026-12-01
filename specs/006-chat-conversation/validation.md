# Validação com modelo real: 006-chat-conversation

**Data**: 2026-11-30 · **Modelo**: `nvidia/nemotron-3-ultra-550b-a55b:free` (sem saída estruturada)
· **Banco**: e-commerce de exemplo, com `loja.clientes.email` bloqueada · **Instância**: isolada,
atualizada a partir da versão anterior, com a coleta de dados permitida e a explicação ligada

Uma tentativa por mensagem, salvo a indicada. Cada resposta foi comparada com uma consulta feita
direto no banco. Os tempos são medidos desde o envio.

## Conversa com complementos (SC-003)

| # | Mensagem | Tabela | Explicação | Avaliação |
|---|---|---|---|---|
| 1 | quantos clientes há por estado? | 9,7 s | 15,6 s | Correta |
| 2 | e só os de São Paulo? | 21,6 s | 24,1 s | Correta, com contexto |
| 3 | quais são os nomes deles? | 11,3 s | 14,7 s | Correta, com contexto |
| 4 | quantos pedidos eles fizeram? | 16,6 s | 18,9 s | Correta, com contexto |
| 5 | e quanto gastaram? | 26,5 s | 34,9 s | Com contexto; soma inclui pedidos cancelados e o texto não diz |
| 6 | ordene do maior para o menor | 21,6 s | 30,2 s | Correta, com contexto; agrupou pelo nome, que juntaria homônimos |

## Perguntas de referência (SC-004 e SC-005)

| # | Pergunta | Tabela | Explicação | Tabela correta | Texto |
|---|---|---|---|---|---|
| 1 | Cinco clientes com mais pedidos | 19,8 s | 24,7 s | Na leitura literal: 50 empatados, mostrou cinco | Números conferem; omite o empate |
| 2 | Total vendido por categoria | 17,6 s | 21,1 s | Na leitura literal: inclui cancelados | Confere |
| 3 | Pedidos por situação | 17,6 s | 20,8 s | Sim | Confere |
| 4 | Clientes por estado | 13,8 s | 18,0 s | Sim | **Erro**: diz “cinco estados” e lista quatro |
| 5 | Produtos sem estoque | **31,0 s** | 33,9 s | Sim | Confere |
| 6 | Ticket médio por mês | 23,4 s | 38,1 s | Na leitura literal: inclui cancelados | Valores conferem; dá janeiro (879,92) como mínimo, que é maio (879,90) |
| 7 | Método de pagamento mais usado | 23,2 s | 25,8 s | **Incompleta**: três empatados, mostrou um | Afirma que um é o mais usado |
| 8 | Pedidos cancelados no último ano | **31,4 s** | 34,6 s | Sim; contou a partir do pedido mais recente | Confere |
| 9 | Produto mais vendido em quantidade | 22,2 s | 24,0 s | **Incompleta**: três empatados, mostrou um | Afirma que um é o mais vendido |
| 10 | Clientes sem nenhum pedido | 13,9 s | sem texto da IA | Sim (nenhum) | “Nenhum resultado encontrado.” |

A pergunta 10 falhou na primeira tentativa, em 3,9 s, porque o provedor informou o modelo como
indisponível; a tela recebeu a mensagem correspondente. A tabela mostra a segunda tentativa.

## Critérios

| Critério | Resultado |
|---|---|
| SC-003: 4 de 5 complementos com contexto | **Atendido**: 5 de 5 |
| SC-004: tabela em até 30 s e explicação em até 60 s em 9 de 10 | **Não atendido**: no roteiro de referência, 8 de 10 tabelas em até 30 s (as outras em 31,0 e 31,4 s). Somando a conversa, 14 de 16. Todas as explicações em até 38,1 s |
| SC-005: números conferem em 9 de 10 explicações | **No limite**: no roteiro de referência, 8 das 9 explicações escritas pela IA conferem; a décima resposta é a mensagem fixa de resultado vazio. Somando a conversa, 14 de 15 |

A escrita do SQL é o que mais demora: a explicação acrescentou de 1,8 a 14,7 s (mediana 3,4 s).

## Revisão depois desta medição

A pedido do usuário, a tela passou a mostrar a resposta inteira de uma vez, e o SC-004 foi reescrito
para “resposta completa em até 60 s em 9 de 10”. A tabela deixou de aparecer antes do texto, então a
primeira informação visível agora chega no tempo da coluna “Explicação”: mediana de 24 s e máximo de
38,1 s entre as respostas concluídas. Pelo texto novo, os tempos acima atendem (10 de 10 no roteiro
de referência, sem contar a tentativa que falhou no provedor). Pelo limite anterior de 30 s para ver
a tabela, seriam 7 de 10. O modelo real não foi chamado de novo.

## Observações

- 16 respostas concluídas e 1 falha do provedor, com 36.571 tokens de entrada e 17.036 de saída, a
  custo zero. Não houve bloqueio por limite de uso.
- A chave não apareceu em respostas nem nos logs. Os valores conferidos nos logs não apareceram, e os
  registros de perguntas e consultas não contêm nomes de clientes.
- Os pedidos ao provedor real não são capturados; o limite de 50 linhas e a ausência de itens
  bloqueados foram conferidos com o provedor substituído.
- Não executado com o modelo real: a seção 1 do `quickstart.md` (resultado com mais de 50 linhas,
  assunto fora do escopo e pedido de apagar dados) e o cancelamento. Foram verificados com o provedor
  substituído.

## Melhorias possíveis

- Orientar o modelo a incluir empates (a explicação não tem como saber deles quando o SQL limita a
  uma linha).
- Orientar a explicação a não resumir contagens e extremos que não estejam no resultado.
- Dizer na resposta quais situações de pedido entraram na soma.
- Testar outro modelo para o tempo da tabela.
