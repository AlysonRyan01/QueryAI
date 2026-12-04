# Feature Specification: Remover a Área de Histórico

**Feature Branch**: `007-remove-history-area`

**Created**: 2026-12-04

**Status**: Draft

**Input**: User description: "acredito que podemos apagar a aba de historicos ja que os historicos ficam no chat"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Navegar sem a área de Histórico (Priority: P1)

O usuário vê no menu apenas áreas com função própria: Início, Conexões, Chat e Configurações. Para
rever o que já perguntou, vai ao Chat, onde as conversas ficam salvas.

**Why this priority**: a área de Histórico está vazia e promete o que o Chat já entrega, o que
confunde sobre onde procurar conversas anteriores.

**Independent Test**: entrar na aplicação, conferir os itens do menu, acessar o endereço antigo do
Histórico e reabrir uma conversa salva pelo Chat.

**Acceptance Scenarios**:

1. **Given** o usuário autenticado, **When** olha o menu em tela larga ou estreita, **Then** vê
   Início, Conexões, Chat e Configurações, sem Histórico.
2. **Given** o usuário autenticado, **When** acessa o endereço antigo do Histórico, **Then** vê a
   página de "não encontrado", como em qualquer endereço inexistente.
3. **Given** conversas salvas antes desta mudança, **When** o usuário abre o Chat, **Then** pode
   listá-las, reabri-las, continuá-las e apagá-las como antes.

### Edge Cases

- Um visitante sem sessão que acessa o endereço antigo é levado ao login, como em qualquer área
  protegida, e depois de entrar vê "não encontrado".
- Um favorito ou link de retorno do login que aponte para o endereço antigo não causa erro.
- Em uma instância sem conta, o endereço antigo continua levando à criação da conta.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O menu principal MUST NOT apresentar a área de Histórico.
- **FR-002**: A área de Histórico MUST deixar de existir; seu endereço MUST ser tratado como
  inexistente, respeitando antes as regras de acesso (criação de conta e login).
- **FR-003**: As conversas do Chat MUST continuar disponíveis para listar, reabrir, continuar e
  apagar, sem mudança de comportamento.
- **FR-004**: Os registros de perguntas e de execuções de consultas MUST continuar sendo gravados e
  preservados, como exige a auditoria.
- **FR-005**: Textos da aplicação e a documentação do produto MUST NOT anunciar uma área ou etapa
  futura de Histórico.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: O menu tem 4 itens, e todos levam a uma área existente.
- **SC-002**: Em tela larga, o usuário reabre uma conversa anterior em até 2 cliques a partir de qualquer
  área.
- **SC-003**: Nenhuma tela ou documento de uso menciona o Histórico como área do produto.
- **SC-004**: Atualizar a instância para esta versão preserva 100% das conversas e dos registros.

## Assumptions

- Esta mudança substitui, na especificação 001, a área de Histórico no layout (FR-021 e cenários da
  história 2) e, nas especificações 004 e 006, a previsão de uma etapa futura de Histórico. Os
  documentos dessas etapas ficam como registro da época.
- Os registros de consultas manuais da tela Consultar e das perguntas anteriores ao chat não
  aparecem em conversas e continuam sem tela própria. Consultar, repetir ou apagar esses registros
  pela interface não está planejado.
- A página Início não muda nesta etapa.
- Nenhum dado é apagado ou convertido.
