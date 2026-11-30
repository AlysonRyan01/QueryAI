# Feature Specification: Pergunta em Linguagem Natural

**Feature Branch**: `005-ai-sql-question`

**Created**: 2026-11-30

**Status**: Draft

**Input**: User description: "pergunta em uma conexão PostgreSQL: a IA gera um SQL somente leitura usando apenas a estrutura liberada, sem receber dados das tabelas; o SQL é mostrado, executado com as proteções atuais e o resultado aparece em tabela. Vamos usar o OpenRouter para isso, consulte a documentacao do OpenRouter"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Perguntar em português e ver o resultado (Priority: P1)

Em uma conexão PostgreSQL, o usuário escreve uma pergunta, como "quais os cinco clientes com mais
pedidos?". A IA escreve a consulta, o sistema a mostra, executa com as proteções já existentes e
apresenta o resultado em tabela.

**Why this priority**: é o propósito do produto.

**Independent Test**: com o banco de exemplo e um modelo já definido, fazer a pergunta e conferir o
SQL mostrado e o resultado; bloquear uma coluna e conferir que ela não é enviada à IA.

**Acceptance Scenarios**:

1. **Given** uma conexão com estrutura lida e a IA configurada, **When** o usuário envia uma
   pergunta, **Then** vê o SQL gerado, o modelo usado e o resultado em tabela.
2. **Given** um SQL gerado que não passa nas verificações, **When** o sistema o avalia, **Then** ele
   não é executado e o usuário vê o SQL, o motivo da recusa e o que fazer.
3. **Given** tabelas ou colunas bloqueadas, **When** a pergunta é enviada, **Then** nada sobre elas é
   enviado à IA.
4. **Given** uma pergunta que a estrutura liberada não permite responder, **When** é enviada,
   **Then** o usuário recebe a explicação e nada é executado.
5. **Given** um SQL gerado e mostrado, **When** o usuário o ajusta e executa, **Then** vale o mesmo
   comportamento de uma consulta escrita por ele.
6. **Given** uma pergunta em andamento, **When** o usuário cancela, **Then** a espera pela IA e a
   consulta no banco são interrompidas e a tela permite perguntar de novo.

---

### User Story 2 - Escolher os modelos de IA (Priority: P2)

Nas configurações, o usuário monta a lista de modelos que quer usar, entre os compatíveis, e define o
padrão. Na hora da pergunta, pode trocar por outro da lista.

**Why this priority**: a qualidade e o custo dependem do modelo, e o projeto exige que a escolha
seja feita pela interface. A US1 precisa de ao menos um modelo definido, então as duas são entregues
juntas.

**Independent Test**: adicionar dois modelos, definir o padrão, perguntar com cada um e conferir o
modelo mostrado.

**Acceptance Scenarios**:

1. **Given** a IA configurada pelo operador, **When** o usuário abre as configurações, **Then** pode
   procurar entre os modelos compatíveis, com nome e preço, e adicioná-los à lista.
2. **Given** um modelo inexistente ou sem uso de ferramentas, **When** o usuário tenta adicioná-lo,
   **Then** é recusado com o motivo.
3. **Given** modelos na lista, **When** o usuário define o padrão, **Then** as próximas perguntas o
   usam, sem reiniciar a instância.
4. **Given** nenhum modelo definido ou nenhuma chave configurada, **When** o usuário abre a tela de
   consulta, **Then** vê o que falta, e a execução de SQL escrito continua funcionando.

---

### User Story 3 - Acompanhar e limitar o uso da IA (Priority: P3)

O usuário vê quanto cada pergunta consumiu e o total da instância, e a instância impõe limites para
evitar gastos inesperados.

**Why this priority**: o usuário paga o provedor com a própria chave. O registro e os limites são
obrigatórios antes de publicar, mas a pergunta pode ser verificada sem a visualização.

**Independent Test**: reduzir o limite diário para duas perguntas, fazer três e conferir a recusa e
os totais.

**Acceptance Scenarios**:

1. **Given** uma pergunta respondida, **When** o resultado aparece, **Then** o usuário vê o consumo e
   o custo informados pelo provedor.
2. **Given** perguntas anteriores, **When** o usuário abre as configurações, **Then** vê o total de
   perguntas, consumo e custo do dia e do mês.
3. **Given** um limite atingido, **When** o usuário pergunta, **Then** é recusado antes de chamar a
   IA, com a informação de quando poderá perguntar de novo.

---

### Edge Cases

- Pergunta vazia ou longa demais: recusada sem chamar a IA.
- Estrutura nunca lida, desatualizada ou sem nenhum item liberado: recusada sem chamar a IA, com o
  caminho para resolver.
- Chave inválida, créditos insuficientes, limite do provedor, conteúdo barrado, modelo indisponível,
  nenhum provedor que atenda à exigência de privacidade ou demora além do limite: mensagem própria
  para cada caso, sem expor a chave nem detalhes internos.
- Falha informada pelo provedor dentro de uma resposta aparentemente bem-sucedida, resposta
  incompleta ou fora do formato esperado: tratada como falha; nada é executado.
- Resposta com texto no lugar de consulta, com vários comandos ou com comando de escrita: recusada
  pelas verificações.
- Nome de tabela ou coluna que contém instruções dirigidas à IA: não muda as proteções aplicadas.
- Pergunta que pede para apagar ou alterar dados: nada é alterado.
- Estrutura liberada grande demais para uma pergunta: o usuário é orientado a bloquear o que não
  precisa, e nada é cortado em silêncio.
- Modelo da lista deixa de existir no provedor: a pergunta falha com orientação para escolher outro.
- Cancelamento: o provedor pode cobrar o que já tiver processado.

## Requirements *(mandatory)*

### Functional Requirements

**Pergunta e resposta**

- **FR-001**: O usuário MUST poder enviar uma pergunta de até 2.000 caracteres em uma conexão
  PostgreSQL e receber o SQL gerado e o resultado em tabela.
- **FR-002**: O SQL gerado MUST ser mostrado ao usuário, inclusive quando recusado ou quando a
  execução falhar, e MUST ser executado automaticamente quando aceito.
- **FR-003**: O SQL gerado MUST passar por todas as proteções aplicadas ao SQL escrito pelo usuário,
  sem exceção nem atalho.
- **FR-004**: A IA MUST responder em um formato fixo, com um comando ou com a explicação de por que
  não há resposta; o que fugir do formato MUST ser tratado como falha.
- **FR-005**: Cada pergunta MUST gerar no máximo um comando para execução; não há correção automática
  nem nova tentativa sem ação do usuário.
- **FR-006**: O usuário MUST poder cancelar uma pergunta em andamento; depois do cancelamento nada
  MUST ser executado.
- **FR-007**: A espera pela IA MUST ter limite de 60 segundos.

**O que é enviado à IA**

- **FR-008**: O sistema MUST enviar apenas a pergunta, instruções próprias e nomes, tipos e
  classificação (tabela ou visão) de itens liberados.
- **FR-009**: Dados das tabelas, resultados, mensagens de erro do banco, itens bloqueados, endereço,
  porta, nome do banco, usuário, senha e qualquer outro segredo MUST NOT ser enviados à IA.
- **FR-010**: O sistema MUST enviar somente a parte da estrutura liberada relevante para a pergunta,
  até um tamanho máximo, e MUST tratar os nomes vindos do banco como dados, nunca como instruções.
- **FR-011**: Por padrão o sistema MUST usar apenas provedores que declaram não coletar nem treinar
  com o conteúdo enviado; se nenhum atender, a pergunta MUST falhar em vez de relaxar a exigência
  sozinho. Somente o operador PODE permitir os demais, por configuração desligada por padrão, e a
  tela MUST avisar enquanto estiver ligada.
- **FR-012**: O sistema MUST NOT enviar ao provedor informações que identifiquem o usuário ou a
  instância além do necessário para autenticar com a chave.
- **FR-013**: A tela MUST informar que a pergunta e os nomes da estrutura liberada são enviados a um
  serviço externo, e que o texto da pergunta vai como foi escrito.

**Configuração**

- **FR-014**: A chave do provedor MUST ser informada pelo operador na configuração da instância e
  MUST NOT aparecer em telas, respostas, erros ou registros. Sem chave, a instância MUST funcionar
  normalmente, apenas sem a pergunta.
- **FR-015**: O usuário MUST poder, pela interface, adicionar e remover modelos de uma lista e definir
  o padrão, e escolher um modelo da lista ao perguntar.
- **FR-016**: Somente modelos existentes no provedor e com uso de ferramentas MUST ser aceitos. A
  garantia de formato fixo MUST ser pedida quando o modelo a oferece; sem ela, a conferência do
  formato continua obrigatória.

**Uso e registro**

- **FR-017**: Cada pergunta MUST ser registrada com data, usuário, conexão, texto, modelo usado, SQL
  gerado, desfecho, consumo, custo, duração e ligação com o registro da execução. Resultados MUST NOT
  ser registrados.
- **FR-018**: O consumo MUST ser contabilizado inclusive em falhas e recusas em que o provedor o
  informar.
- **FR-019**: A instância MUST impor limites configuráveis pelo operador de perguntas por minuto
  (padrão 10), por dia (padrão 200), de tamanho de cada pedido e resposta e de consultas que a IA
  faz à estrutura em uma pergunta, verificados antes ou durante a chamada.
- **FR-020**: O usuário MUST ver o consumo e o custo de cada pergunta e os totais do dia e do mês.

**Acesso e interface**

- **FR-021**: Todas as operações MUST exigir a conta autenticada.
- **FR-022**: A pergunta MUST estar na tela de consulta da conexão, com mensagens em português,
  estados de andamento e uso em telas a partir de 360 px.

### Key Entities

- **Pergunta**: o texto escrito pelo usuário para uma conexão.
- **Modelo Disponível**: modelo escolhido pelo usuário, com identificação, nome e indicação de padrão.
- **Registro de Pergunta**: cada tentativa, com modelo, SQL gerado, desfecho (respondida, sem
  resposta, recusada, falha da IA, cancelada, limite atingido), consumo, custo e duração, ligada ao
  Registro de Consulta quando houver execução.
- **Estrutura, Bloqueios e Registro de Consulta**: já existentes.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Em 100% dos testes, o conteúdo enviado à IA não contém dados das tabelas, itens
  bloqueados, dados de conexão nem segredos.
- **SC-002**: 100% dos comandos gerados passam pelas mesmas verificações do SQL escrito, inclusive
  em uma coleção de respostas maliciosas simuladas.
- **SC-003**: Com o banco de exemplo e um modelo recomendado, ao menos 8 de 10 perguntas de
  referência produzem o resultado correto na primeira tentativa.
- **SC-004**: Em 9 de 10 perguntas de referência, o resultado aparece em até 30 segundos.
- **SC-005**: Depois do cancelamento, a tela fica disponível em até 2 segundos e nenhuma consulta é
  iniciada.
- **SC-006**: 100% das perguntas, com sucesso ou não, aparecem no registro com o modelo usado.
- **SC-007**: A partir de uma instância com chave configurada e estrutura lida, o usuário escolhe um
  modelo e obtém a primeira resposta em menos de 3 minutos.
- **SC-008**: Atualizar a instância para esta versão preserva 100% dos dados existentes, com ou sem
  chave configurada.

## Assumptions

- O provedor de IA é o OpenRouter, definido pela constituição e pelo pedido; o usuário tem conta,
  chave e créditos nele.
- Somente PostgreSQL.
- A pergunta é independente: sem memória das anteriores (conversa fica para a feature 006).
- O SQL gerado é executado sem confirmação, porque as proteções valem para ele e a execução é somente
  leitura.
- O resultado não é enviado de volta à IA; explicação em texto fica fora desta etapa.
- Exigir provedores que não coletam dados reduz os modelos disponíveis, em especial os gratuitos,
  que também têm limites próprios de uso no provedor. Quem permitir a coleta aceita que perguntas e
  nomes da estrutura sejam guardados e usados em treinamento.
- Modelos sem garantia de formato fixo podem falhar mais vezes.
- A política de dados é a declarada pelos provedores ao OpenRouter; o sistema não tem como
  verificá-la.
- Bloquear um item o esconde da IA. Visões liberadas continuam podendo expor itens bloqueados no
  resultado, que não vai para a IA.
- O texto da pergunta e o SQL gerado são guardados e podem conter dados digitados pelo usuário.
- Gráficos, explicações, histórico pela interface, conversa, outros provedores e exportação ficam
  fora do escopo.
- Os testes automatizados usam um substituto da IA, sem chamadas pagas; SC-003, SC-004 e SC-007 são
  conferidos manualmente.
