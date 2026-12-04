# Feature Specification: Somente PostgreSQL

**Feature Branch**: `main` (sem branch de feature)

**Created**: 2026-12-04

**Status**: Draft

**Input**: User description: "remova tudo sobre sql server do projeto, vamos usar apenas postgresql"

> **Mudança posterior (2026-12-04)**: como o produto nunca rodou em produção, as migrations foram
> reunidas em uma só, `InitialCreate`. A história 2, FR-004, FR-005 e SC-003 deixam de valer: não há
> atualização a partir de versões anteriores à 0.9.0.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Cadastrar conexões somente PostgreSQL (Priority: P1)

O usuário cadastra, testa, edita e remove conexões PostgreSQL sem precisar escolher o tipo de banco.
SQL Server deixa de ser oferecido em qualquer parte do produto.

**Why this priority**: o produto só consulta PostgreSQL; oferecer o cadastro de outro banco promete o
que ele não faz e aumenta o que precisa ser mantido.

**Independent Test**: cadastrar, testar, editar e remover uma conexão PostgreSQL e confirmar que
nenhuma tela menciona SQL Server nem pede o tipo de banco.

**Acceptance Scenarios**:

1. **Given** o formulário de nova conexão, **When** o usuário o abre, **Then** não há escolha de tipo
   de banco, e os valores sugeridos são os do PostgreSQL.
2. **Given** conexões PostgreSQL já cadastradas, **When** a instância é atualizada, **Then** continuam
   funcionando sem recadastro, com estrutura, escopo, conversas e registros preservados.
3. **Given** uma tentativa de cadastrar ou alterar uma conexão como SQL Server por qualquer meio,
   **When** é enviada, **Then** é recusada.

---

### User Story 2 - Atualizar uma instância que tem conexões SQL Server (Priority: P2)

O operador atualiza uma instância em que havia conexões SQL Server cadastradas. A aplicação sobe
normalmente, e essas conexões deixam de existir.

**Why this priority**: sem isto, uma instalação antiga poderia falhar ao abrir a lista de conexões.

**Independent Test**: partir de uma instância na versão anterior com uma conexão de cada tipo,
atualizar e conferir a lista.

**Acceptance Scenarios**:

1. **Given** uma instância com conexões SQL Server, **When** é atualizada, **Then** inicia sem erro,
   as conexões SQL Server e suas credenciais são removidas e as demais permanecem.
2. **Given** o guia de instalação, **When** o operador lê a seção de atualização, **Then** é avisado,
   antes de atualizar, de que as conexões SQL Server serão apagadas.
3. **Given** uma instância sem conexões SQL Server, **When** é atualizada, **Then** nenhum dado é
   apagado.

### Edge Cases

- Uma instância cuja única conexão era SQL Server fica sem conexões, e o Chat orienta a cadastrar uma.
- Reiniciar a instância depois da atualização não remove mais nada.
- Um endereço salvo de uma conexão removida mostra que ela não foi encontrada.
- Registros de auditoria que mencionem uma conexão removida permanecem legíveis.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O sistema MUST suportar somente conexões PostgreSQL.
- **FR-002**: A interface MUST NOT pedir o tipo de banco nem mencionar SQL Server.
- **FR-003**: O sistema MUST recusar a criação ou alteração de conexões de outro tipo.
- **FR-004**: A atualização MUST remover automaticamente as conexões SQL Server e suas credenciais, uma
  única vez, preservando todos os demais dados.
- **FR-005**: O guia de instalação MUST avisar sobre essa remoção e recomendar cópia de segurança antes
  de atualizar.
- **FR-006**: O produto, seus testes, sua documentação de uso e a constituição do projeto MUST deixar
  de prever suporte a SQL Server.
- **FR-007**: Desenvolver e testar o projeto MUST NOT exigir um servidor SQL Server.
- **FR-008**: As verificações de segurança, o escopo autorizado e o comportamento das conexões
  PostgreSQL MUST permanecer iguais.

### Key Entities

- **Conexão**: banco PostgreSQL cadastrado; deixa de ter tipo selecionável pelo usuário.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Nenhuma tela, documento de uso ou parte ativa do projeto menciona SQL Server, salvo o
  aviso de atualização e o histórico das etapas anteriores.
- **SC-002**: O cadastro de uma conexão pede um campo a menos.
- **SC-003**: Atualizar a instância preserva 100% das conexões PostgreSQL, conversas e registros.
- **SC-004**: A verificação automatizada completa roda sem nenhum servidor SQL Server.

## Assumptions

- As conexões SQL Server de instalações existentes são apagadas na atualização, sem conversão nem
  exportação. Elas só permitiam cadastro e teste, então não têm estrutura, conversas nem consultas.
- "Tudo" abrange o produto e o que se mantém vivo no projeto. As especificações de etapas anteriores e
  o histórico de mudanças da estrutura de dados permanecem como registro da época.
- A constituição precisa de emenda: hoje ela adia SQL Server para depois do MVP e permite manter o
  cadastro já entregue.
- Continua possível acrescentar outros bancos no futuro, como a constituição exige.
- Esta mudança parte das features 007 e 008.
