# Feature Specification: Chat sobre os Dados

**Feature Branch**: `006-chat-conversation`

**Created**: 2026-11-30

**Status**: Draft

**Input**: User description: "chat na aba Chat sobre uma conexão PostgreSQL: o usuário conversa em português e a IA mantém o contexto das perguntas anteriores; cada resposta mostra uma explicação em texto e, logo abaixo, a tabela com o resultado, com o SQL recolhido; para explicar, a IA recebe no máximo 50 linhas do resultado, o usuário é avisado disso e pode desligar a explicação; se o resultado for cortado, o texto informa; as conversas ficam salvas; o chat responde apenas sobre os dados do banco; o painel Perguntar sai da tela Consultar"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Perguntar no chat e receber texto e tabela (Priority: P1)

Na aba Chat, o usuário escolhe uma conexão PostgreSQL e escreve uma pergunta. A resposta aparece como
mensagem: uma explicação em texto, logo abaixo a tabela com o resultado e o SQL recolhido, que pode
ser aberto.

**Why this priority**: é a forma principal de usar o produto.

**Independent Test**: com o banco de exemplo, perguntar "quais os cinco clientes com mais pedidos?"
e conferir o texto, a tabela, o SQL e o que foi enviado à IA.

**Acceptance Scenarios**:

1. **Given** uma conexão pronta e a IA configurada, **When** o usuário envia uma pergunta, **Then**
   vê a pergunta e a resposta com explicação, tabela abaixo e SQL recolhido.
2. **Given** uma resposta em andamento, **When** alguma etapa ainda não terminou, **Then** o usuário
   vê a pergunta e um indicador de andamento; a explicação, a tabela e o SQL aparecem juntos ao
   final.
3. **Given** um resultado com mais de 50 linhas, **When** a explicação é mostrada, **Then** a
   resposta informa que o texto considerou apenas as primeiras 50, e a tabela mostra o resultado
   permitido.
4. **Given** um SQL recusado pelas verificações ou com falha no banco, **When** a resposta aparece,
   **Then** mostra o motivo e o SQL, sem enviar nada do resultado à IA.
5. **Given** uma mensagem que não é sobre os dados da conexão, **When** é enviada, **Then** o chat
   informa que só responde sobre esses dados e nenhuma consulta é executada.
6. **Given** uma resposta em andamento, **When** o usuário cancela, **Then** o que estava em curso é
   interrompido, nada mais é executado nem enviado, a tela mostra apenas que a resposta foi cancelada
   e ele pode perguntar de novo.
7. **Given** a primeira visita ao chat, **When** o usuário vai perguntar, **Then** vê antes o aviso de
   que linhas do resultado são enviadas ao provedor para escrever a explicação.

---

### User Story 2 - Continuar e retomar conversas (Priority: P2)

O usuário faz perguntas em sequência, como "e só os de São Paulo?", e a IA entende pelo que veio
antes. As conversas ficam salvas para reabrir, continuar ou apagar.

**Why this priority**: é o que transforma perguntas soltas em conversa. A US1 já entrega valor sem
isto.

**Independent Test**: perguntar, fazer um complemento que dependa da anterior, sair, reabrir a
conversa, continuar e apagá-la.

**Acceptance Scenarios**:

1. **Given** uma pergunta respondida, **When** o usuário envia um complemento que depende dela,
   **Then** a consulta gerada considera o assunto anterior.
2. **Given** conversas anteriores, **When** o usuário abre o Chat, **Then** vê a lista, com título,
   conexão e data, e pode reabrir uma ou iniciar outra.
3. **Given** uma conversa reaberta, **When** ela é mostrada, **Then** aparecem perguntas,
   explicações e SQL; cada tabela é obtida de novo somente quando o usuário pedir, com aviso de que
   os dados podem ter mudado desde a explicação.
4. **Given** uma conversa, **When** o usuário a apaga e confirma, **Then** ela e seus textos deixam
   de existir.
5. **Given** uma conversa de uma conexão removida, **When** é reaberta, **Then** pode ser lida e
   apagada, mas não continuada.

---

### User Story 3 - Controlar a explicação e acompanhar o uso (Priority: P3)

O usuário desliga a explicação quando não quer que linhas do resultado saiam do servidor e acompanha
o consumo de cada conversa.

**Why this priority**: dá controle sobre a exposição de dados e o custo. O aviso e o limite de
linhas já valem na US1.

**Independent Test**: desligar a explicação, perguntar e conferir que nenhuma linha foi enviada;
conferir o consumo da conversa.

**Acceptance Scenarios**:

1. **Given** a explicação desligada, **When** o usuário pergunta, **Then** recebe a tabela e o SQL, e
   nenhum dado do resultado é enviado à IA.
2. **Given** a explicação desligada, **When** o usuário reinicia a instância ou volta mais tarde,
   **Then** ela continua desligada até ele ligar de novo.
3. **Given** uma conversa, **When** o usuário a consulta, **Then** vê o consumo e o custo de cada
   resposta e o total da conversa.

---

### Edge Cases

- Mensagem vazia ou longa demais: recusada sem chamar a IA.
- Resultado sem linhas: a resposta informa que nada foi encontrado, sem pedir explicação à IA.
- Resultado cortado pelo limite de linhas ou tamanho da execução: a resposta informa o corte.
- Valores muito grandes ou linhas largas: o que é enviado respeita um tamanho máximo, e a resposta
  informa quando menos de 50 linhas couberam.
- Falha, limite ou demora da IA ao escrever a explicação: a tabela e o SQL continuam visíveis, com o
  aviso de que a explicação não pôde ser gerada.
- Texto no resultado com instruções dirigidas à IA: não provoca nenhuma ação, consulta ou envio.
- Explicação com formatação ou marcação: mostrada como texto comum.
- Complemento ambíguo ou sem assunto anterior: o chat explica o que não entendeu, sem executar.
- Conversa longa: apenas as trocas mais recentes servem de contexto.
- Item bloqueado depois de uma resposta: o novo bloqueio vale ao obter a tabela de novo e nas
  próximas perguntas; textos já salvos permanecem até a conversa ser apagada.
- Sem chave, sem modelo ou estrutura nunca lida ou desatualizada: o chat mostra o que falta.
- Limite de perguntas atingido: informado com o horário de liberação.
- Saída da tela durante uma resposta: tratada como cancelamento.

## Requirements *(mandatory)*

### Functional Requirements

**Conversa**

- **FR-001**: O usuário MUST poder iniciar, na aba Chat, uma conversa ligada a uma conexão
  PostgreSQL e enviar perguntas de até 2.000 caracteres.
- **FR-002**: Cada resposta MUST apresentar, nesta ordem, a explicação em texto, a tabela com o
  resultado e o SQL recolhido.
- **FR-003**: A tela MUST mostrar cada resposta de uma só vez, depois que todas as etapas
  terminarem, com um indicador de andamento até lá.
- **FR-004**: Todo SQL gerado no chat MUST passar pelas mesmas proteções do SQL escrito pelo usuário.
- **FR-005**: Cada pergunta MUST gerar no máximo uma consulta, sem correção automática.
- **FR-006**: O chat MUST responder somente sobre os dados da conexão; para outros assuntos, MUST
  informar o limite sem executar consulta.
- **FR-007**: A IA MUST receber como contexto no máximo as 10 trocas anteriores da conversa,
  limitadas a perguntas e SQL.
- **FR-008**: O usuário MUST poder cancelar uma resposta em qualquer etapa.

**Explicação e dados enviados**

- **FR-009**: Para explicar, o sistema MUST enviar à IA somente a pergunta, o SQL, os nomes das
  colunas e no máximo 50 linhas do resultado, dentro de um tamanho máximo.
- **FR-010**: Linhas ou resultados anteriores MUST NOT ser enviados como contexto de novas perguntas,
  nem as explicações já escritas.
- **FR-011**: Fora da explicação, continuam valendo as restrições de envio da pergunta em linguagem
  natural: nada de dados de conexão, segredos ou itens bloqueados.
- **FR-012**: A explicação MUST NOT poder provocar consultas, envios ou outras ações, e MUST ser
  mostrada como texto comum, identificada como gerada por IA.
- **FR-013**: Quando a explicação considerar só parte do resultado, o sistema MUST informar quantas
  linhas foram consideradas, por um aviso próprio que não dependa do texto da IA.
- **FR-014**: O chat MUST avisar, antes da primeira pergunta e de forma permanente enquanto a
  explicação estiver ligada, que linhas do resultado são enviadas ao provedor; quando a coleta de
  dados estiver permitida, MUST avisar que esses dados podem ser guardados e usados em treinamento.
- **FR-015**: O usuário MUST poder desligar e ligar a explicação; a escolha MUST permanecer salva, e
  com ela desligada nenhum dado de resultado MUST ser enviado.

**Conversas salvas**

- **FR-016**: Conversas MUST ser salvas com título (a primeira pergunta, encurtada), conexão, datas e,
  por troca, pergunta, SQL, explicação, desfecho, modelo e consumo.
- **FR-017**: Tabelas de resultado MUST NOT ser salvas; ao reabrir, o usuário MUST poder obter a
  tabela novamente executando o SQL salvo, com as proteções vigentes.
- **FR-018**: O usuário MUST poder listar, reabrir, continuar e apagar conversas, com confirmação ao
  apagar.
- **FR-019**: Apagar uma conversa MUST remover seus textos; os registros de perguntas e execuções,
  que não guardam resultados nem explicações, permanecem.
- **FR-020**: Explicações e resultados MUST NOT aparecer em logs.

**Uso, acesso e interface**

- **FR-021**: Cada pergunta do chat MUST contar nos limites existentes uma única vez, e o consumo de
  todas as suas chamadas, inclusive a explicação, MUST ser contabilizado por resposta, por conversa e
  nos totais.
- **FR-022**: O usuário MUST poder escolher o modelo, entre os da lista, em cada pergunta.
- **FR-023**: Todas as operações MUST exigir a conta autenticada.
- **FR-024**: O painel de perguntas MUST sair da tela de consulta, que permanece para SQL escrito pelo
  usuário.
- **FR-025**: A tela MUST ter mensagens em português, indicador de andamento e uso a partir de
  360 px.
- **FR-026**: O chat MUST ocupar toda a área disponível, como nos assistentes de conversa: lista de
  conversas ao lado, mensagens em uma coluna central com rolagem própria e campo de mensagem fixo
  embaixo. Em conversa nova, o campo aparece no centro. Enter envia e Shift+Enter quebra a linha.

### Key Entities

- **Conversa**: sequência de trocas sobre uma conexão, com título e datas.
- **Troca**: pergunta e resposta, com SQL, explicação, quantidade de linhas consideradas, desfecho,
  modelo e consumo, ligada aos registros de pergunta e de execução.
- **Preferência de Explicação**: ligada ou desligada na instância.
- **Resultado**: existe apenas durante a exibição e, em parte, no pedido de explicação.
- **Conexão, Estrutura, Modelos e Registros**: já existentes.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Em 100% dos testes, nenhum pedido à IA contém mais de 50 linhas de resultado, dados de
  itens bloqueados, dados de conexão ou segredos, e com a explicação desligada não contém nenhum
  dado de resultado.
- **SC-002**: 100% das consultas geradas passam pelas mesmas verificações, inclusive quando
  perguntas, nomes ou dados contêm instruções maliciosas.
- **SC-003**: Em um roteiro de referência com complementos, ao menos 4 de 5 perguntas que dependem da
  anterior são respondidas considerando o contexto.
- **SC-004**: Com o banco de exemplo e um modelo recomendado, a resposta completa aparece em até 60
  segundos em 9 de 10 perguntas.
- **SC-005**: Em 9 de 10 explicações de referência, os números citados conferem com a tabela.
- **SC-006**: Depois do cancelamento, a tela fica disponível em até 2 segundos.
- **SC-007**: Reabrir uma conversa mostra seus textos em até 2 segundos, sem chamar a IA.
- **SC-008**: Atualizar a instância para esta versão preserva 100% dos dados existentes.

## Assumptions

- Somente PostgreSQL e o provedor, os modelos, a chave e os limites já existentes.
- Uma conversa trata de uma única conexão.
- A explicação vem ligada, como pedido; o aviso aparece antes da primeira pergunta.
- Cada resposta com explicação faz mais uma chamada ao provedor, o que reduz o número de perguntas
  possíveis em planos gratuitos.
- A explicação pode estar errada; a tabela é a fonte confiável.
- Explicações salvas podem citar valores das tabelas. Por isso ficam apenas na conversa, que o
  usuário pode apagar, e nunca em logs ou registros.
- O contexto sem resultados limita complementos como "e o segundo colocado?" quando dependem de
  valores; a IA precisa deduzir pela pergunta e pelo SQL anteriores.
- Visões liberadas continuam podendo expor itens bloqueados, e agora esses valores podem ir à IA na
  explicação.
- Perguntas registradas antes desta etapa não viram conversas.
- Gráficos, exportação, busca nas conversas, renomear conversas, compartilhamento e a tela de
  Histórico ficam fora do escopo.
- Os testes automatizados usam um substituto da IA; SC-003, SC-004 e SC-005 são conferidos
  manualmente.
