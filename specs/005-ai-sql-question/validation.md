# Validação com modelo real: 005-ai-sql-question

**Data**: 2026-11-30 · **Modelo**: `nvidia/nemotron-3-ultra-550b-a55b:free` (sem saída estruturada)
· **Banco**: e-commerce de exemplo, com `loja.clientes.email` bloqueada · **Instância**: isolada,
atualizada a partir da versão anterior, com a coleta de dados permitida

Uma tentativa por pergunta. Cada resposta foi comparada à mão com uma consulta de referência.

| # | Pergunta | Tempo | Avaliação |
|---|---|---|---|
| 1 | Cinco clientes com mais pedidos | 18,3 s | Correta (há empate entre todos) |
| 2 | Total vendido por categoria | 23,6 s | Correta na leitura literal: inclui pedidos cancelados |
| 3 | Pedidos por situação | 12,0 s | Correta |
| 4 | Clientes por estado | 21,6 s | Correta |
| 5 | Produtos sem estoque | 19,6 s | Correta (filtrou ativos; o único é ativo) |
| 6 | Ticket médio por mês | 23,4 s | Correta na leitura literal: inclui pedidos cancelados |
| 7 | Método de pagamento mais usado | 18,1 s | **Incompleta**: três métodos empatados, mostrou um |
| 8 | Pedidos cancelados no último ano | 24,4 s | Resultado correto; contou a partir do pedido mais recente, não de hoje |
| 9 | Produto mais vendido em quantidade | 15,9 s | **Incompleta**: três produtos empatados, mostrou um |
| 10 | Clientes sem nenhum pedido | 25,7 s | Correta (nenhum) |

| Critério | Resultado |
|---|---|
| SC-003: 8 de 10 corretas | **8 de 10 apenas aceitando a leitura literal** das perguntas 2 e 6. Excluindo cancelados, 6 de 10 |
| SC-004: 9 de 10 em até 30 s | Atendido: 10 de 10, entre 12,0 e 25,7 s |
| SC-007: primeira resposta em menos de 3 min | 1,8 s de configuração e 18,3 s de resposta, por script; o tempo de uma pessoa na tela não foi medido |

Os 10 SQL passaram pelas verificações e executaram. Cada pergunta usou 3 chamadas, com cerca de
1.500 a 2.000 tokens de entrada e 500 a 1.100 de saída, a custo zero. A chave não apareceu em
respostas nem nos logs. O limite de 60 s e o formato foram respeitados em todas.

Melhorias possíveis: orientar o modelo a incluir empates e dizer na pergunta quais situações de
pedido contam.
