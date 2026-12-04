# Tasks: Chat como Página Inicial

**Input**: Design documents from `specs/008-chat-as-home/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ui-routes.md, quickstart.md

**Tests**: obrigatórios (Princípio V da constituição).

**Organization**: por história. Trabalho direto na `main`, sem branch. Não há fase de fundação.

## Phase 1: Setup

- [X] T001 Registrar a linha de base com `npm test` e `npm run lint` em `web/`

## Phase 2: User Story 1 - Entrar direto no Chat (Priority: P1) 🎯 MVP

**Goal**: `/` leva ao Chat e a página Início deixa de existir.

**Independent Test**: abrir `/` com sessão, sair e entrar de novo; nos dois casos aparece o Chat.

### Tests (escrever antes e ver falhar)

- [X] T002 [P] [US1] Em `web/src/app/guards.test.jsx`: no teste "sends a signed-in user from account creation to the home page", esperar `pathname` `/chat`; adicionar teste em que `/` com sessão termina em `/chat` com `router.state.historyAction` igual a `REPLACE` e mostra o título `Chat`; adicionar teste em que "Voltar ao início", clicado em `/nao-existe`, termina em `/chat`; no teste do menu, remover a expectativa do texto "Suas consultas recentes aparecerão aqui"
- [X] T003 [P] [US1] Em `web/src/pages/Login/LoginPage.test.jsx`, no teste "ignores external redirect targets", esperar `pathname` `/chat`; manter o teste de retorno à página pedida
- [X] T004 [P] [US1] Em `web/src/pages/Setup/SetupPage.test.jsx`, no teste de criação da conta, esperar `pathname` `/chat` e trocar a expectativa do título "Olá, Ana" pelo título `Chat`

### Implementation

- [X] T005 [US1] Em `web/src/app/router.jsx`, trocar o elemento da rota `/` por `<Navigate to="/chat" replace />` (de `react-router`) e remover o import de `HomePage`; não alterar os destinos `/` de login, criação de conta, troca de senha e página "não encontrada"
- [X] T006 [US1] Apagar `web/src/pages/Home/HomePage.jsx` e a pasta `web/src/pages/Home/` (depende de T005)

**Checkpoint**: testes de T002 a T004 passam.

## Phase 3: User Story 2 - Menu com o Chat em primeiro (Priority: P2)

**Goal**: menu com Chat, Conexões e Configurações, nessa ordem.

**Independent Test**: conferir itens, ordem e destaque do item atual.

### Tests (escrever antes e ver falhar)

- [X] T007 [US2] Em `web/src/app/guards.test.jsx`, no teste "shows the layout with all areas": comparar os textos dos links de `Navegação principal`, na ordem, com `['Chat', 'Conexões', 'Configurações']`, e verificar que o link `Chat` tem `aria-current="page"` ao abrir `/`

### Implementation

- [X] T008 [US2] Em `web/src/components/Layout/Sidebar.jsx`: deixar `NAV_ITEMS` na ordem Chat, Conexões, Configurações; remover o item Início, o import `LayoutDashboard` e a propriedade `end`, que só ele usava

**Checkpoint**: `npm test` em `web/` passa.

## Phase 4: Polish

- [X] T009 [P] Mudar a versão de 0.7.0 para 0.8.0 em `Directory.Build.props`, `docker-compose.yml` (duas ocorrências), `web/Dockerfile` (duas), `src/QueryAI.Api/Dockerfile` (duas), `web/vite.config.js` (`0.8.0-dev`), `web/package.json` e nas duas entradas do próprio projeto em `web/package-lock.json` (não alterar versões de dependências)
- [X] T010 Rodar `npm test`, `npm run lint` e `npm run build` em `web/` e `dotnet build QueryAI.slnx` sem novos avisos (sem SDK .NET 10 local, usar o contêiner do SDK sobre uma cópia do projeto)
- [ ] T011 Executar os cenários de `specs/008-chat-as-home/quickstart.md`, anotando o resultado em `specs/008-chat-as-home/validation.md`; atualizar a instância em execução só com autorização do usuário

## Dependencies & Execution Order

```text
T001 → (T002, T003, T004) → T005 → T006 → T007 → T008 → T009 → T010 → T011
```

A US2 vem depois da US1: sem o redirecionamento, tirar o item Início deixaria `/` fora do menu.

## Parallel Opportunities

T002, T003 e T004 (arquivos diferentes).

## Implementation Strategy

**MVP**: T001–T006 (US1). **Publicável**: T001–T011.

**Pré-requisitos locais**: Node.js 24, Docker e, para T011, uma instância com conta e uma conversa
salva.
