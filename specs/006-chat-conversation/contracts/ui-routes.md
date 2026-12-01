# Contrato de interface: Chat sobre os Dados

## `/chat` e `/chat/:id`

- A página ocupa toda a área abaixo da barra superior, sem rolagem própria: lista de conversas à
  esquerda e conversa à direita, com as mensagens em uma coluna central que rola e o campo fixo
  embaixo.
- Lista de conversas (título, conexão, data), **Nova conversa** e **Apagar** com confirmação. Em
  telas estreitas a lista fica recolhida acima da conversa.
- Conversa nova: saudação e campo no centro, com seletor de **Conexão** (só PostgreSQL). Conversa
  existente: conexão fixa, mostrada no alto com o consumo total.
- No campo, o interruptor **Explicar resultados**; abaixo dele, quando ligado, o aviso: "Para explicar,
  até 50 linhas do resultado são enviadas ao OpenRouter e ao provedor do modelo." Com a coleta
  permitida, acrescenta: "A coleta de dados está permitida: essas linhas podem ser guardadas e usadas
  em treinamento." Continua o aviso sobre o envio da pergunta e dos nomes liberados.
- Campo **Mensagem** (2.000 caracteres) que cresce com o texto, seletor **Modelo** e o botão
  **Enviar**, que vira **Cancelar** durante a resposta. Enter envia; Shift+Enter quebra a linha.
- Cada troca: a pergunta; a resposta com, nesta ordem, explicação (rótulo "Explicação gerada por
  IA", texto simples) ou o motivo de não haver, aviso de linhas consideradas, tabela, e **SQL**
  recolhido; modelo, tokens e custo.
- Durante a resposta: a pergunta e "Pensando...". Nada da resposta aparece antes do fim; ao
  cancelar, aparece só "Resposta cancelada.". Em falha ou interrupção, aparece o que chegou, com o
  erro.
- Troca reaberta: sem tabela, com **Mostrar resultado** e o aviso "Os dados podem ter mudado desde
  esta resposta."
- Total de tokens e custo da conversa.
- Sem chave, modelo ou conexão PostgreSQL: mensagem com o caminho para resolver. Conexão removida:
  leitura e exclusão apenas.
- Sair da tela ou trocar de conversa cancela a resposta em andamento.

## `/conexoes/:id/consulta`

Sem o painel **Perguntar**; um link "Perguntar no chat" leva a `/chat` com a conexão escolhida.

Mensagens em português e uso a partir de 360 px.
