# Tasks: Remover a Área de Histórico

**Input**: Design documents from `specs/007-remove-history-area/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ui-routes.md, quickstart.md

**Tests**: obrigatórios (Princípio V da constituição).

**Organization**: há uma única história. Não há fase de fundação, pois nada a bloqueia.

## Phase 1: Setup

- [X] T001 Criar a branch `007-remove-history-area` a partir de `main`, preservando `specs/007-remove-history-area/` e `.specify/feature.json`
- [X] T002 Registrar a linha de base com `npm test` e `npm run lint` em `web/` (instalar com `npm ci` se faltar `web/node_modules`)

## Phase 2: User Story 1 - Navegar sem a área de Histórico (Priority: P1) 🎯 MVP

**Goal**: o menu tem Início, Conexões, Chat e Configurações, e `/historico` não existe mais.

**Independent Test**: entrar, conferir o menu, abrir `/historico` e reabrir uma conversa pelo Chat.

### Tests (escrever antes e ver falhar)

- [X] T003 [US1] Em `web/src/app/guards.test.jsx`: no teste "shows the layout with all areas", esperar `Início`, `Conexões`, `Chat` e `Configurações` e afirmar que o menu não contém `Histórico`; tirar `/historico` do `it.each` de estados vazios; adicionar teste em que `/historico` com sessão mostra "Página não encontrada". Manter os testes que usam `/historico` para as guardas sem conta e sem sessão, pois cobrem os casos de borda da spec

`web/src/pages/Login/LoginPage.test.jsx` não muda: o teste de retorno do login para `/historico` cobre o favorito antigo, que não pode causar erro.

### Implementation

- [X] T004 [P] [US1] Em `web/src/components/Layout/Sidebar.jsx`, remover o item `{ to: '/historico', label: 'Histórico', icon: History }` de `NAV_ITEMS` e o import `History` de `lucide-react`
- [X] T005 [P] [US1] Em `web/src/app/router.jsx`, remover o import de `HistoryPage` e a rota `/historico`, sem redirecionamento
- [X] T006 [US1] Apagar `web/src/pages/History/HistoryPage.jsx` e a pasta `web/src/pages/History/` (depende de T005)

**Checkpoint**: `npm test` em `web/` passa.

## Phase 3: Polish

- [X] T007 [P] Em `README.md`, no bloco **Status**, trocar "Gráficos e histórico chegam nas próximas etapas" por "Gráficos chegam nas próximas etapas"
- [X] T008 [P] Mudar a versão de 0.6.0 para 0.7.0 em `Directory.Build.props`, `docker-compose.yml` (duas ocorrências), `web/Dockerfile` (duas), `src/QueryAI.Api/Dockerfile` (duas), `web/vite.config.js` (`0.7.0-dev`), `web/package.json` e nas duas entradas do próprio projeto em `web/package-lock.json` (não alterar versões de dependências)
- [X] T009 Rodar `npm test`, `npm run lint` e `npm run build` em `web/` e `dotnet build QueryAI.slnx` sem novos avisos
- [ ] T010 Executar os cenários manuais de `specs/007-remove-history-area/quickstart.md`, anotando o resultado em `specs/007-remove-history-area/validation.md`

## Dependencies & Execution Order

```text
T001 → T002 → T003 → (T004, T005) → T006 → (T007, T008) → T009 → T010
```

## Parallel Opportunities

T004 com T005; T007 com T008. São arquivos diferentes.

## Implementation Strategy

**MVP**: T001–T006 entregam a história. **Publicável**: T001–T010.

**Pré-requisitos locais**: Node.js 24, SDK .NET 10 e, para T010, a instância de desenvolvimento com
Docker, uma conta e uma conversa salva.
