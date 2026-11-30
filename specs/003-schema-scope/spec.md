# Feature Specification: Estrutura do Banco e Escopo de Consulta

**Feature Branch**: `003-schema-scope`

**Created**: 2026-11-30

**Status**: Draft

**Input**: User description: "leitura da estrutura de uma conexão PostgreSQL e definição das tabelas e colunas que podem ser consultadas"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Ver a estrutura de um banco (Priority: P1)

O usuário abre uma conexão PostgreSQL cadastrada e vê as tabelas e visões que o usuário daquela
conexão consegue ler, agrupadas por schema. Ao abrir uma tabela, vê as colunas e o tipo de cada
uma.

**Why this priority**: sem conhecer a estrutura não há como decidir o que pode ser consultado, nem
montar consultas nas próximas etapas.

**Independent Test**: abrir a estrutura de um banco de exemplo e conferir que os schemas, as
tabelas, as visões e as colunas legíveis aparecem com seus tipos.

**Acceptance Scenarios**:

1. **Given** uma conexão PostgreSQL cuja estrutura nunca foi lida, **When** o usuário abre a
   estrutura, **Then** o sistema lê o banco e lista schemas, tabelas, visões e colunas com tipos.
2. **Given** uma estrutura já lida, **When** o usuário abre a estrutura de novo, mesmo com o banco
   fora do ar, **Then** o sistema mostra a cópia guardada e a data da leitura.
3. **Given** tabelas ou colunas que o usuário da conexão não tem permissão de ler, **When** a
   estrutura é lida, **Then** elas não aparecem.
4. **Given** um banco inacessível ou uma credencial recusada na primeira leitura, **When** o
   usuário abre a estrutura, **Then** o sistema informa o motivo e permite tentar de novo.
5. **Given** uma conexão SQL Server, **When** o usuário vê a lista de conexões, **Then** a opção de
   estrutura não é oferecida para ela.

---

### User Story 2 - Definir o que pode ser consultado (Priority: P2)

O usuário marca tabelas, visões ou colunas que ficam fora do alcance das consultas, por exemplo
colunas com dados pessoais. Tudo o que não for bloqueado pode ser consultado. Essa definição é o
escopo que as próximas etapas obedecerão.

**Why this priority**: o produto só pode executar consultas respeitando o que o usuário autorizou;
precisa existir antes da execução.

**Independent Test**: bloquear uma tabela e uma coluna de outra tabela, recarregar a página e
confirmar que os bloqueios continuam; liberar de novo e confirmar.

**Acceptance Scenarios**:

1. **Given** uma estrutura lida, **When** o usuário bloqueia uma tabela ou visão, **Then** ela e
   todas as suas colunas aparecem como não consultáveis.
2. **Given** uma tabela liberada, **When** o usuário bloqueia uma coluna, **Then** apenas essa
   coluna fica não consultável.
3. **Given** uma tabela com colunas bloqueadas individualmente, **When** o usuário bloqueia a
   tabela e depois a libera, **Then** as colunas bloqueadas individualmente continuam bloqueadas.
4. **Given** bloqueios salvos, **When** o usuário volta à estrutura em outro momento, **Then** os
   bloqueios continuam como foram deixados.
5. **Given** uma estrutura com muitas tabelas, **When** o usuário busca por um nome, **Then** só
   aparecem os itens correspondentes.

---

### User Story 3 - Atualizar a estrutura sem perder o escopo (Priority: P3)

Quando o banco externo muda, o usuário pede a atualização. O sistema traz o que mudou, mantém os
bloqueios do que continua existindo e informa o que entrou, saiu e deixou de estar bloqueado.

**Why this priority**: bancos mudam com o tempo; sem atualização a cópia fica errada, mas o valor
das duas primeiras histórias já existe sem ela.

**Independent Test**: bloquear itens, alterar o banco de exemplo (criar, remover e renomear),
atualizar e conferir os bloqueios e o resumo.

**Acceptance Scenarios**:

1. **Given** itens bloqueados que continuam existindo, **When** a estrutura é atualizada, **Then**
   os bloqueios são mantidos.
2. **Given** uma tabela ou coluna nova no banco, **When** a estrutura é atualizada, **Then** ela
   aparece liberada e é contada no resumo.
3. **Given** um item bloqueado removido ou renomeado no banco, **When** a estrutura é atualizada,
   **Then** ele deixa de aparecer e o resumo informa que o bloqueio foi descartado.
4. **Given** uma falha durante a atualização, **When** ela termina, **Then** a cópia anterior e os
   bloqueios permanecem intactos e o motivo é informado.
5. **Given** uma conexão cujo endereço, porta, banco ou usuário foi alterado depois da leitura,
   **When** o usuário abre a estrutura, **Then** o sistema avisa que ela está desatualizada e pede a
   atualização.

---

### Edge Cases

- Banco sem nenhuma tabela legível: a tela informa que não há itens e lembra de conferir as
  permissões do usuário da conexão.
- Atualização feita depois de o usuário do banco perder permissões: os itens que deixaram de ser
  legíveis somem e o resumo informa os bloqueios descartados.
- Chave de criptografia trocada: a atualização informa que a senha salva não pode ser lida; a cópia
  anterior continua visível.
- Tabela dividida em partes (particionada): aparece como uma única tabela; bloqueá-la bloqueia o
  acesso aos dados de todas as partes.
- Leitura que passa do limite de tempo: é interrompida com mensagem clara, sem salvar resultado
  parcial.
- Conexão removida enquanto a estrutura está aberta: a próxima ação informa que a conexão não
  existe mais.
- Remoção de uma conexão: a cópia da estrutura e os bloqueios são apagados junto.

## Requirements *(mandatory)*

### Functional Requirements

**Leitura**

- **FR-001**: O usuário MUST poder abrir a estrutura de uma conexão PostgreSQL, vendo schemas,
  tabelas, visões e colunas com seus tipos.
- **FR-002**: O sistema MUST mostrar somente tabelas, visões e colunas que o usuário de banco da
  conexão tem permissão de ler, sem itens internos do próprio banco de dados.
- **FR-003**: Partes de tabelas particionadas MUST NOT aparecer como itens separados.
- **FR-004**: O sistema MUST ler o banco externo apenas na primeira abertura e quando o usuário
  pedir atualização; nas demais aberturas MUST mostrar a cópia guardada com a data da leitura.
- **FR-005**: A leitura MUST apenas consultar informações sobre a estrutura, sem alterar nada no
  banco externo e sem ler dados das tabelas.
- **FR-006**: A leitura MUST ter limite de 60 segundos e MUST NOT guardar resultado parcial; em
  caso de falha, MUST informar o motivo em linguagem clara, sem detalhes internos.
- **FR-007**: A estrutura MUST estar disponível apenas para conexões PostgreSQL; para outros tipos o
  sistema MUST NOT oferecer a opção e MUST recusar o pedido.

**Escopo de consulta**

- **FR-008**: O usuário MUST poder bloquear e liberar tabelas, visões e colunas. Tudo o que não
  estiver bloqueado é consultável.
- **FR-009**: Uma coluna MUST ser considerada não consultável quando ela ou a sua tabela estiver
  bloqueada; os dois bloqueios MUST ser independentes.
- **FR-010**: A estrutura MUST permitir busca pelo nome de schema, tabela, visão ou coluna.

**Atualização**

- **FR-011**: Ao atualizar, o sistema MUST manter os bloqueios dos itens que continuam existindo,
  descartar os de itens que deixaram de aparecer e incluir os itens novos como liberados.
- **FR-012**: Após atualizar, o sistema MUST informar quantos itens entraram, quantos saíram e
  quais bloqueios foram descartados.
- **FR-013**: Quando o endereço, a porta, o banco ou o usuário de uma conexão mudar, o sistema MUST
  marcar a estrutura como desatualizada até a próxima atualização bem-sucedida.
- **FR-014**: Remover uma conexão MUST apagar a cópia da estrutura e os bloqueios.

**Segurança, registro e interface**

- **FR-015**: Todas as operações MUST exigir a conta autenticada da instância.
- **FR-016**: A senha da conexão MUST NOT aparecer em telas, respostas, mensagens de erro ou
  registros.
- **FR-017**: Cada leitura do banco externo MUST ser registrada com conexão, usuário, data,
  duração, quantidade de itens e resultado; cada mudança de bloqueio MUST ser registrada como evento
  de segurança.
- **FR-018**: A interface MUST ter mensagens em português, indicar carregamento e funcionar em telas
  a partir de 360 px.

### Key Entities

- **Item da Estrutura**: schema, tabela, visão ou coluna lida do banco externo, com nome, tipo
  (nas colunas), posição na hierarquia e indicação de bloqueio.
- **Leitura da Estrutura**: data da última leitura bem-sucedida de uma conexão e indicação de estar
  desatualizada.
- **Conexão**: já existente; passa a ter no máximo uma cópia de estrutura.
- **Evento de Auditoria de Segurança**: já existente; ganha o evento de mudança de escopo.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Para um banco com 1.000 tabelas, a estrutura fica navegável em até 10 segundos na
  primeira leitura.
- **SC-002**: O usuário encontra uma coluna específica e a bloqueia em menos de 1 minuto.
- **SC-003**: 100% dos bloqueios de itens que continuam existindo são preservados após uma
  atualização.
- **SC-004**: Nenhum item que o usuário do banco não pode ler aparece na estrutura (verificado por
  testes automatizados).
- **SC-005**: Atualizar a instância para esta versão preserva 100% da conta, das conexões e dos
  demais dados existentes.

## Assumptions

- Somente PostgreSQL nesta etapa, conforme a constituição (versão 4.0.0). Conexões SQL Server
  continuam podendo ser cadastradas e testadas.
- O escopo é definido por bloqueio: itens novos entram liberados, para não exigir configuração antes
  do primeiro uso. Consequência: renomear no banco um item bloqueado o devolve como liberado, e o
  resumo da atualização é o aviso.
- Nenhuma consulta de dados é executada nesta etapa. Execução de consultas, exigência de usuário
  somente leitura, proteção das chaves de sessão guardadas no banco interno, IA, chat e histórico
  ficam para as próximas etapas.
- As próximas etapas só poderão consultar itens presentes numa estrutura atualizada e não
  bloqueados; o que não estiver na estrutura é considerado fora do escopo.
- Bloquear um schema inteiro de uma vez, descrições ou apelidos para tabelas e colunas e
  atualização automática ficam fora do escopo.
- A instância é de usuário único (spec 001); não há escopo por pessoa.
- A leitura da estrutura usa a exceção de leitura de catálogo da constituição (versão 4.1.0,
  Princípio I).
