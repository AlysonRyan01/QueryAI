# Implementation Plan: Remover a Área de Histórico

**Branch**: `007-remove-history-area` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/007-remove-history-area/spec.md`

## Summary

Remover a área de Histórico da aplicação web: item de menu, rota e página. O endereço `/historico`
passa a cair na rota genérica de "não encontrado", já protegida pelas regras de acesso. Backend,
banco e API não mudam. A versão passa a 0.7.0.

## Technical Context

**Language/Version**: JavaScript (React 19)

**Primary Dependencies**: React Router, lucide-react (já usadas; nada novo)

**Storage**: N/A (nenhuma mudança de dados)

**Testing**: Vitest e Testing Library; ESLint

**Target Platform**: navegador, servido pelo contêiner `web`

**Project Type**: aplicação web (a mudança fica em `web/` e na documentação)

**Performance Goals**: N/A

**Constraints**: sem comentários no código; conversas e registros intactos

**Scale/Scope**: 1 página removida, 2 arquivos de aplicação e 1 de teste alterados

## Constitution Check

*GATE: avaliado antes da pesquisa e reavaliado depois do desenho, com o mesmo resultado.*

| Princípio | Avaliação |
|---|---|
| I. Execução de SQL segura | Não afetado; nenhuma rota de execução muda. Registros de execução continuam. |
| II. IA mediada por ferramentas | Não afetado. |
| III. Clean Architecture | Backend não muda. |
| IV. Abstrações de provedor | Não afetado. |
| V. Testes | Testes da interface atualizados para o menu de 4 itens e o endereço removido. |
| VI. Self-hosted e segredos | Controle de acesso não muda; o endereço removido continua atrás das mesmas guardas. |
| VII. Assíncrono e resiliente | Não afetado. |
| VIII. Observabilidade | Não afetado. |
| IX. Custos de IA | Não afetado. |
| X. Incremental e simples | Só remove código; sem redirecionamento nem substituto. |

**Gates**: aprovados, sem violações. Revisão de segurança dedicada não se aplica, pois validador de
SQL, controle de acesso e credenciais não mudam. OpenAPI não muda.

## Project Structure

### Documentation (this feature)

```text
specs/007-remove-history-area/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── ui-routes.md
├── checklists/
│   └── requirements.md
└── tasks.md             # criado por /speckit-tasks
```

### Source Code (repository root)

```text
web/src/
├── pages/History/HistoryPage.jsx        # remover
├── app/router.jsx                       # remover import e rota
├── app/guards.test.jsx                  # menu e endereço removido
└── components/Layout/Sidebar.jsx        # remover item e ícone

README.md                                # não anunciar Histórico
Directory.Build.props, docker-compose.yml, web/package.json, web/package-lock.json,
web/vite.config.js, web/Dockerfile, src/QueryAI.Api/Dockerfile   # versão 0.7.0
```

**Structure Decision**: estrutura existente; nenhuma pasta nova.

## Complexity Tracking

Sem violações.
