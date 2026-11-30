# Feature Specification: Conexões com Bancos de Dados

**Feature Branch**: `002-database-connections`

**Created**: 2026-11-26

**Status**: Draft

**Input**: User description: "vamos implementar a parte de conexoes agora"

## Clarifications

### Session 2026-11-26

- Mudança de escopo: a instância é de **usuário único** (ver spec 001). Não há papéis nem permissões por conexão; o usuário da instância gerencia e usa todas as conexões. A antiga história de concessão de acesso por usuário foi removida.

### Session 2026-11-30

- Q: Ao editar uma conexão, o sistema reutiliza a senha salva? → A: Não. A senha é exigida em toda edição (substitui a resposta anterior, que a exigia só quando o destino mudava).
- Q: Com a conexão criptografada ligada, o sistema verifica o certificado do servidor de banco antes de enviar a senha? → A: Não. A conexão é apenas criptografada; o certificado nunca é verificado.
- Q: O que o sistema recusa quando uma conexão aponta para o banco interno da própria instância? → A: Nada. Não há verificação nem configuração para isso; é uma conexão como qualquer outra.
- Q: O usuário pode salvar uma conexão não testada ou cujo teste falhou? → A: Sim, sempre. O resultado do teste não é guardado.
- Redução de escopo para o MVP: saem estrutura e escopo autorizado (vão para a feature de consultas), aviso de permissão de escrita, desativar/reativar, histórico de testes, tela de detalhes e controle de concorrência; as categorias de falha e os eventos de auditoria foram reduzidos.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Cadastrar, testar e listar conexões (Priority: P1)

O usuário abre a área Conexões, escolhe o tipo de banco, informa nome de exibição, endereço,
porta, nome do banco, usuário e senha do banco, e pode testar a conexão antes de salvar. O sistema
informa se conseguiu conectar e, em caso de falha, o motivo em linguagem clara. Ao salvar, a
conexão aparece na lista, de onde pode ser testada de novo; a senha nunca volta a ser exibida.

**Why this priority**: sem conexões cadastradas, nenhuma das próximas etapas (metadados, agente
de IA, chat) tem sobre o que operar. É a menor fatia que entrega valor visível.

**Independent Test**: cadastrar uma conexão com um banco, testá-la com sucesso, salvá-la e vê-la
listada; depois testar com senha errada e ver a mensagem de falha.

**Acceptance Scenarios**:

1. **Given** o usuário autenticado e um banco acessível, **When** ele preenche os dados e clica
   em testar, **Then** o sistema confirma a conexão em até 15 segundos.
2. **Given** dados com senha incorreta, **When** o usuário testa a conexão, **Then** o sistema
   informa que as credenciais foram recusadas, sem revelar detalhes internos.
3. **Given** um endereço inacessível, **When** o usuário testa, **Then** o sistema informa em no
   máximo 15 segundos que o servidor não foi alcançado.
4. **Given** uma conexão salva, **When** o usuário consulta a lista, **Then** a senha não aparece
   em nenhuma tela, resposta ou registro.
5. **Given** um nome de exibição já usado por outra conexão, **When** o usuário tenta salvar,
   **Then** o sistema recusa com mensagem clara.
6. **Given** uma conexão não testada ou cujo teste falhou, **When** o usuário salva, **Then** a
   conexão é salva.

---

### User Story 2 - Editar e remover conexões (Priority: P2)

O usuário altera os dados de uma conexão, informando a senha novamente, e remove conexões que não
serão mais usadas.

**Why this priority**: credenciais mudam e bancos são desativados; sem manutenção, conexões ficam
quebradas ou expostas por mais tempo que o necessário.

**Independent Test**: editar o endereço de uma conexão, informar a senha, testar de novo; remover a
conexão e confirmar que some da lista.

**Acceptance Scenarios**:

1. **Given** uma conexão salva, **When** o usuário edita qualquer dado sem informar a senha,
   **Then** o sistema pede a senha e não salva.
2. **Given** uma conexão salva, **When** o usuário informa uma nova senha e salva, **Then** a nova
   senha substitui a anterior e a antiga não é recuperável.
3. **Given** uma conexão, **When** o usuário a remove e confirma, **Then** ela e suas credenciais
   são apagadas.

---

### Edge Cases

- Instância iniciada sem a chave de criptografia de credenciais, ou com valor de exemplo: a
  inicialização falha com mensagem clara, como já acontece com as demais configurações
  obrigatórias.
- Chave de criptografia trocada pelo operador depois de existirem conexões: o teste das conexões
  existentes informa "credenciais ilegíveis" até o usuário editar e informar a senha de novo; a
  aplicação continua funcionando.
- Banco inexistente, criptografia incompatível com o banco externo e demais erros: o teste informa
  falha e orienta a revisar o nome do banco e a opção de conexão criptografada.
- Conexão removida em uma aba e editada em outra: a edição falha com aviso de que a conexão não
  existe mais.

## Requirements *(mandatory)*

### Functional Requirements

**Cadastro e manutenção**

- **FR-001**: O sistema MUST suportar conexões com bancos PostgreSQL e SQL Server.
- **FR-002**: O usuário MUST poder cadastrar uma conexão informando nome de exibição (único, 2 a
  80 caracteres), tipo de banco, endereço, porta, nome do banco, usuário do banco, senha, opção de
  conexão criptografada e descrição opcional. Com a opção ligada, o tráfego MUST ser criptografado
  e o certificado do servidor de banco não é verificado, de modo que certificados autoassinados são
  aceitos.
- **FR-003**: O usuário MUST poder testar uma conexão antes de salvar e a qualquer momento depois;
  o teste MUST terminar em no máximo 15 segundos e informar sucesso, credenciais recusadas,
  servidor inalcançável (inclui tempo esgotado), credenciais ilegíveis ou outro erro.
- **FR-004**: O sistema MUST permitir salvar uma conexão sem teste ou com teste que falhou.
- **FR-005**: O usuário MUST poder editar todos os dados de uma conexão e MUST informar a senha em
  cada edição, para salvar ou testar os dados alterados. A senha guardada MUST ser usada apenas
  com o destino com que foi salva.
- **FR-006**: O usuário MUST poder remover conexões; a remoção MUST pedir confirmação e apagar as
  credenciais.
- **FR-007**: O sistema MUST tratar uma conexão que aponte para o banco interno da própria
  instância como qualquer outra, sem verificação nem bloqueio específico.
- **FR-008**: Todas as operações de conexões MUST exigir a conta autenticada da instância.

**Proteção de credenciais**

- **FR-009**: As senhas de conexão MUST ser guardadas criptografadas com uma chave fornecida pelo
  operador na configuração da instância; sem essa chave, a instância MUST recusar iniciar.
- **FR-010**: As senhas MUST NOT aparecer em telas, respostas do servidor, mensagens de erro ou
  logs, e MUST ser descriptografadas somente no momento de abrir a conexão.
- **FR-011**: Se a senha guardada não puder ser lida com a chave atual, o teste da conexão MUST
  informar "credenciais ilegíveis".

**Auditoria e interface**

- **FR-012**: O sistema MUST registrar como eventos de segurança a criação, a edição e a remoção
  de conexões, com data e hora.
- **FR-013**: A área Conexões MUST substituir o estado vazio atual por lista e formulário de
  cadastro e edição, com mensagens em português, estados de carregamento, orientação para usar um
  usuário de banco somente leitura e uso em telas a partir de 360 px.

### Key Entities

- **Conexão**: acesso cadastrado a um banco externo. Atributos: nome de exibição (único), tipo de
  banco, endereço, porta, nome do banco, usuário do banco, senha criptografada, opção de conexão
  criptografada, descrição, datas de criação e alteração.
- **Evento de Auditoria de Segurança**: já existente; ganha os eventos de conexões.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: O usuário cadastra, testa e salva uma conexão nova em menos de 2 minutos.
- **SC-002**: 100% dos testes de conexão terminam, com sucesso ou falha, em até 15 segundos.
- **SC-003**: Nenhuma senha de conexão aparece em telas, respostas, erros ou logs (verificado por
  testes automatizados que procuram a senha usada nos testes em respostas e logs).
- **SC-004**: 100% das operações de conexões recusam acesso sem autenticação (verificado por
  testes automatizados).
- **SC-005**: Atualizar a instância para esta versão preserva 100% da conta e dos dados
  existentes.

## Assumptions

- Esta etapa cobre cadastro, teste, edição e remoção de conexões. Nenhuma consulta é executada nos
  bancos externos.
- Leitura da estrutura, escopo autorizado, execução de consultas, agente de IA e chat ficam para
  as próximas etapas.
- O usuário de banco cadastrado deve ter permissão somente de leitura. Nesta etapa isso é
  orientação ao usuário; a etapa que executar consultas MUST garantir a exigência antes de executar.
- Instância de usuário único (spec 001): não há permissões por conexão.
- Autenticação nos bancos externos é por usuário e senha. Autenticação integrada do Windows,
  certificados de cliente e túneis SSH ficam fora do escopo.
- A troca de chave de criptografia com recriptografia automática fica fora do escopo.
- A conexão criptografada protege contra leitura passiva do tráfego, mas não confirma a
  identidade do servidor de banco: um interceptador ativo na rede poderia se passar por ele e
  receber a senha. Esse risco é aceito; a rede entre a instância e os bancos é responsabilidade do
  operador.
- Quem usa a instância é o dono dela, por isso conectar ao próprio banco interno é permitido.
- A instância precisa ter acesso de rede aos bancos externos; liberar esse acesso é
  responsabilidade do operador.
