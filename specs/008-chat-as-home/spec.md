# Feature Specification: Chat como Página Inicial

**Feature Branch**: `008-chat-as-home`

**Created**: 2026-12-04

**Status**: Draft

**Input**: User description: "vamos remover a aba \"Inicial\" e deixar o chat como inicial, tambem vamos mover a aba \"Chat\" para cima de \"Conexoes\""

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Entrar direto no Chat (Priority: P1)

Ao abrir a aplicação, criar a conta ou entrar, o usuário já está no Chat, pronto para perguntar. A
área Início deixa de existir.

**Why this priority**: perguntar aos dados é o uso principal do produto, e a área Início está vazia.

**Independent Test**: abrir o endereço principal da instância com sessão, sair, entrar de novo e
conferir que nos dois casos o Chat aparece.

**Acceptance Scenarios**:

1. **Given** o usuário autenticado, **When** abre o endereço principal da aplicação, **Then** vê o
   Chat, pronto para uma conversa nova.
2. **Given** a página de login, **When** o usuário entra sem ter pedido outra página, **Then** chega
   ao Chat.
3. **Given** uma instância sem conta, **When** o usuário cria a conta, **Then** entra autenticado e
   chega ao Chat.
4. **Given** o usuário autenticado, **When** tenta abrir o login ou a criação de conta, ou conclui a
   troca de senha, **Then** chega ao Chat.
5. **Given** um endereço inexistente, **When** o usuário escolhe voltar ao início, **Then** chega ao
   Chat.
6. **Given** um visitante sem sessão que pediu uma página específica, **When** entra, **Then** chega
   à página pedida.

---

### User Story 2 - Menu com o Chat em primeiro (Priority: P2)

O menu mostra, nesta ordem, Chat, Conexões e Configurações.

**Why this priority**: a ordem do menu passa a refletir o uso; a US1 já entrega valor sem isto.

**Independent Test**: conferir os itens, a ordem e o item destacado em tela larga e estreita.

**Acceptance Scenarios**:

1. **Given** o usuário autenticado, **When** olha o menu, **Then** vê exatamente Chat, Conexões e
   Configurações, nessa ordem, sem Início.
2. **Given** o usuário que chegou pelo endereço principal, ou que está em uma conversa, **When** olha
   o menu, **Then** o item Chat aparece destacado.

### Edge Cases

- Instância recém-instalada, sem conexão pronta ou sem a IA configurada: o Chat, agora primeira tela,
  mostra o que falta e como chegar lá.
- Um favorito do endereço principal continua funcionando e leva ao Chat.
- Depois de chegar ao Chat pelo endereço principal, o botão "voltar" do navegador não prende o
  usuário em um vai e volta.
- Endereços de conversas salvas continuam abrindo a mesma conversa.
- Sem sessão, o endereço principal continua levando ao login ou à criação de conta.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A área Início MUST deixar de existir, no menu e como página.
- **FR-002**: O endereço principal da aplicação MUST levar o usuário autenticado ao Chat, respeitando
  antes as regras de acesso.
- **FR-003**: Todo destino que antes era o Início (após entrar, criar a conta, trocar a senha e
  "voltar ao início") MUST resultar no Chat.
- **FR-004**: Uma página específica pedida antes do login MUST continuar sendo o destino depois de
  entrar.
- **FR-005**: O menu MUST apresentar Chat, Conexões e Configurações, nessa ordem, destacando a área
  atual.
- **FR-006**: Como primeira tela, o Chat MUST orientar o usuário quando não for possível perguntar,
  indicando o que falta e o caminho para resolver.
- **FR-007**: Conversas, seus endereços e o comportamento do Chat MUST permanecer iguais.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Com a instância pronta, o usuário pode digitar a primeira pergunta sem nenhum clique no
  menu depois de entrar.
- **SC-002**: O menu tem 3 itens, e todos levam a uma área com função.
- **SC-003**: Em uma instância recém-instalada, o usuário chega da primeira tela ao cadastro de
  conexão em até 2 cliques.
- **SC-004**: Atualizar a instância para esta versão preserva 100% dos dados existentes.

## Assumptions

- "Aba Inicial" é a área Início do menu.
- A saudação com o nome do usuário, hoje no Início, deixa de existir; o nome continua no menu do
  usuário e em Configurações.
- A promessa de mostrar consultas recentes no Início é abandonada; as conversas recentes ficam no
  Chat.
- Esta mudança parte da feature 007 (sem Histórico) e substitui, nas especificações 001 e 007, o
  Início e a ordem do menu. Os documentos anteriores ficam como registro da época.
- Nenhum dado é criado, apagado ou convertido.
