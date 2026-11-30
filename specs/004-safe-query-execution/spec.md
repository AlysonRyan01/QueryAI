# Feature Specification: Execução Segura de Consultas

**Feature Branch**: `004-safe-query-execution`

**Created**: 2026-11-30

**Status**: Draft

**Input**: User description: "execução segura de consultas SQL somente leitura em conexões PostgreSQL, respeitando os bloqueios da estrutura, com tempo limite, máximo de linhas, exigência de usuário somente leitura, registro de cada consulta e uma tela simples para escrever o SQL e ver o resultado"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Executar uma consulta de leitura e ver o resultado (Priority: P1)

O usuário escolhe uma conexão PostgreSQL, escreve uma consulta SQL, executa e vê o resultado em uma
tabela, com a quantidade de linhas e a duração. Só uma consulta de leitura é aceita por vez; qualquer
outro comando é recusado antes de chegar ao banco.

**Why this priority**: é o caminho pelo qual toda consulta passará, inclusive as que a IA vier a
escrever.

**Independent Test**: no banco de exemplo, executar uma consulta com junção e agrupamento e conferir
o resultado; tentar apagar dados e conferir a recusa.

**Acceptance Scenarios**:

1. **Given** uma conexão pronta para consulta, **When** o usuário executa uma consulta de leitura,
   **Then** vê os nomes das colunas, as linhas, a quantidade e a duração.
2. **Given** um comando que altera dados, estrutura ou permissões, **When** o usuário tenta
   executar, **Then** é recusado com o motivo e nada é enviado ao banco.
3. **Given** dois ou mais comandos no mesmo texto, **When** o usuário tenta executar, **Then** é
   recusado.
4. **Given** uma consulta com mais de 1.000 linhas, **When** ela é executada, **Then** o usuário vê
   as primeiras 1.000 e o aviso de que o resultado foi cortado.
5. **Given** uma consulta que passa de 30 segundos, **When** o limite é atingido, **Then** ela é
   interrompida no banco e o usuário é informado.
6. **Given** uma consulta com erro apontado pelo banco, **When** ela é executada, **Then** o usuário
   vê a mensagem do banco sobre a consulta, sem dados da conexão.

---

### User Story 2 - Garantir que só o autorizado é consultado (Priority: P2)

O sistema recusa a consulta que use algo bloqueado ou fora da estrutura, que dependa de uma
estrutura desatualizada ou que seria executada por um usuário de banco capaz de escrever. A recusa
explica o motivo e o que fazer.

**Why this priority**: sem isto a execução não pode ser liberada; a US1 e a US2 são entregues
juntas. Estão separadas para poderem ser verificadas uma a uma.

**Independent Test**: bloquear uma coluna e tentar consultá-la de várias formas; usar um usuário de
banco com permissão de escrita; alterar o banco depois da leitura da estrutura.

**Acceptance Scenarios**:

1. **Given** uma tabela ou coluna bloqueada, **When** a consulta a usa em qualquer ponto (resultado,
   filtro, junção, agrupamento, ordenação ou subconsulta), **Then** é recusada indicando o item.
2. **Given** uma tabela com coluna bloqueada, **When** a consulta pede todas as colunas, **Then** é
   recusada indicando a coluna bloqueada.
3. **Given** uma consulta que usa um item que não está na estrutura, incluindo itens internos do
   banco e partes de tabelas particionadas, **When** o usuário executa, **Then** é recusada.
4. **Given** uma estrutura nunca lida ou desatualizada, **When** o usuário tenta executar, **Then** é
   recusado com o caminho para ler a estrutura.
5. **Given** uma tabela usada na consulta que mudou no banco desde a última leitura, **When** o
   usuário executa, **Then** é recusado pedindo a atualização da estrutura.
6. **Given** um usuário de banco com permissão de alterar dados ou estrutura, **When** o usuário
   tenta executar, **Then** é recusado orientando a usar um usuário somente leitura.
7. **Given** uma conexão que aponta para o banco interno do próprio QueryAI, **When** a consulta usa
   uma tabela interna dele, **Then** é recusada.

---

### User Story 3 - Cancelar consultas e saber o que as visões expõem (Priority: P3)

O usuário interrompe uma consulta demorada e é avisado de que visões liberadas podem mostrar dados
de itens que bloqueou.

**Why this priority**: melhora o controle do usuário; a segurança das histórias anteriores não
depende disto.

**Independent Test**: executar uma consulta lenta e cancelar; bloquear uma tabela usada por uma
visão e conferir o aviso.

**Acceptance Scenarios**:

1. **Given** uma consulta em execução, **When** o usuário cancela, **Then** ela é interrompida no
   banco e a tela permite executar outra.
2. **Given** ao menos um item bloqueado e ao menos uma visão liberada na conexão, **When** o usuário
   abre a estrutura ou a tela de consulta, **Then** vê o aviso com os nomes das visões liberadas.

---

### Edge Cases

- Texto vazio, só comentários ou longo demais: recusado com mensagem clara.
- Comando de escrita escondido em subconsulta ou em bloco nomeado, em comentário malformado ou com
  variações de maiúsculas: recusado.
- Consulta que o sistema não consegue analisar por completo: recusada; na dúvida, não executa.
- Função fora da lista de funções de leitura permitidas: recusada indicando a função.
- Resultado sem linhas: a tela mostra as colunas e informa que não há linhas.
- Valores nulos são diferenciados de texto vazio; valores muito grandes são encurtados na tela com
  indicação; resultado acima de 5 MB é cortado com aviso.
- Banco inacessível, senha recusada ou senha salva ilegível: mensagem como no teste de conexão.
- Conexão removida ou editada com a tela aberta: a execução é recusada com orientação.
- Item bloqueado enquanto a tela está aberta: a próxima execução já o respeita.

## Requirements *(mandatory)*

### Functional Requirements

**Execução**

- **FR-001**: O usuário MUST poder executar uma consulta SQL de leitura em uma conexão PostgreSQL e
  ver colunas, linhas, quantidade de linhas e duração.
- **FR-002**: O sistema MUST aceitar somente um comando de leitura por execução e MUST recusar,
  antes de enviar ao banco, qualquer comando que altere dados, estrutura, permissões, sessão ou
  bloqueios de registros, inclusive quando escondido dentro de outra consulta.
- **FR-003**: A verificação MUST analisar a estrutura do comando, não apenas procurar palavras; o
  que não puder ser analisado ou reconhecido MUST ser recusado.
- **FR-004**: Somente funções de uma lista de funções de leitura consideradas seguras MUST ser
  aceitas.
- **FR-005**: A execução MUST ocorrer em modo somente leitura no banco, com limite de 30 segundos e
  no máximo 1.000 linhas e 5 MB de resultado, impostos pelo sistema independentemente do texto da
  consulta.

**Autorização**

- **FR-006**: Tabelas e visões MUST ser identificadas com o schema (por exemplo, `loja.clientes`).
- **FR-007**: A consulta MUST usar somente tabelas, visões e colunas presentes na estrutura e não
  bloqueadas, em qualquer ponto do comando; pedir todas as colunas de um item que tenha coluna
  bloqueada MUST ser recusado.
- **FR-008**: A execução MUST ser recusada quando a estrutura nunca foi lida, está desatualizada ou
  quando um item usado mudou no banco desde a última leitura.
- **FR-009**: A execução MUST ser recusada quando o usuário de banco da conexão puder alterar dados
  ou estrutura.
- **FR-010**: Consultas MUST NOT acessar as tabelas internas do próprio QueryAI, mesmo por uma
  conexão que aponte para o banco interno.
- **FR-011**: A recusa MUST informar o motivo, o item envolvido quando houver e o que fazer.

**Controle e registro**

- **FR-012**: O usuário MUST poder cancelar uma consulta em execução, interrompendo-a no banco.
- **FR-013**: Cada tentativa de execução MUST ser registrada de forma permanente com data, usuário,
  conexão, texto da consulta, resultado da verificação, resultado da execução, duração e quantidade
  de linhas. Os dados retornados MUST NOT ser registrados.
- **FR-014**: Quando houver item bloqueado e visão liberada na conexão, a tela de estrutura e a de
  consulta MUST avisar que visões podem expor itens bloqueados, listando as visões liberadas.

**Acesso e interface**

- **FR-015**: Todas as operações MUST exigir a conta autenticada; a execução MUST estar disponível
  apenas para conexões PostgreSQL.
- **FR-016**: A senha da conexão MUST NOT aparecer em telas, respostas, erros ou registros.
- **FR-017**: A tela de consulta MUST ter campo de texto para o SQL, botões de executar e cancelar,
  tabela de resultado, mensagens em português, estados de carregamento e uso em telas a partir de
  360 px.

- **FR-018**: A tela MUST mostrar o comando efetivamente executado, que pode diferir do texto
  digitado por restringir cada tabela às colunas permitidas.

### Key Entities

- **Consulta**: o texto SQL escrito pelo usuário para uma conexão.
- **Registro de Consulta**: cada tentativa, com data, usuário, conexão (identificação e nome), texto,
  verificação, situação (recusada, concluída, falha, cancelada, tempo esgotado), motivo, duração e
  quantidade de linhas.
- **Resultado**: colunas, linhas e indicação de corte; existe apenas durante a exibição.
- **Estrutura e Bloqueios**: já existentes; definem o que pode ser consultado.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% dos comandos de uma coleção de tentativas de escrita, múltiplos comandos e
  contornos conhecidos são recusados sem chegar ao banco.
- **SC-002**: Em 100% dos testes, nenhum resultado contém dados de colunas bloqueadas das tabelas
  consultadas.
- **SC-003**: Nenhuma consulta permanece em execução no banco por mais de 30 segundos, e o
  cancelamento a interrompe em até 2 segundos.
- **SC-004**: 100% das tentativas de execução, aceitas ou recusadas, aparecem no registro.
- **SC-005**: Um resultado de 1.000 linhas aparece na tela em até 3 segundos além do tempo gasto
  pelo banco.
- **SC-006**: A partir de uma conexão com estrutura lida, o usuário executa a primeira consulta em
  menos de 1 minuto.
- **SC-007**: Atualizar a instância para esta versão preserva 100% da conta, conexões, estrutura e
  bloqueios.

## Assumptions

- Somente PostgreSQL, conforme a constituição. Conexões SQL Server não oferecem a tela de consulta.
- Os limites de 30 segundos, 1.000 linhas e 5 MB são fixos nesta etapa.
- Permissões apenas para criar objetos temporários não contam como permissão de escrita, porque o
  PostgreSQL as concede por padrão; comandos que os criariam são recusados de qualquer forma.
- A lista de funções permitidas começa com as de uso comum em análise (agregação, texto, números,
  datas, conversão e janelas) e cresce conforme a necessidade.
- Bloquear uma tabela não bloqueia automaticamente as visões que a usam; o sistema apenas avisa, sem
  analisar quais visões dependem de quais itens.
- A proteção das chaves de sessão guardadas no banco interno por criptografia fica para outra etapa;
  aqui o acesso a elas por consultas é impedido (FR-010).
- O texto das consultas é guardado como foi escrito e pode conter dados digitados pelo usuário.
- Os registros permanecem quando a conexão é removida. Consultar, repetir ou apagar registros pela
  interface fica para a etapa de histórico.
- Geração de SQL por IA, explicações, gráficos, exportação de resultados, consultas salvas e
  destaque de sintaxe ficam fora do escopo.
- Há uma única conta (spec 001); a consulta é executada uma de cada vez por tela.
