# Implementation Plan: Chat como Página Inicial

**Branch**: `main` (sem branch de feature) | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/008-chat-as-home/spec.md`

## Summary

O endereço principal `/` passa a redirecionar para `/chat`, a página Início é removida e o menu fica
com Chat, Conexões e Configurações. Backend, banco e API não mudam. A versão passa a 0.8.0.

## Technical Context

**Language/Version**: JavaScript (React 19)

**Primary Dependencies**: React Router, lucide-react (já usadas; nada novo)

**Storage**: N/A (nenhuma mudança de dados)

**Testing**: Vitest e Testing Library; ESLint

**Target Platform**: navegador, servido pelo contêiner `web`

**Project Type**: aplicação web (a mudança fica em `web/`)

**Performance Goals**: N/A

**Constraints**: sem comentários no código; endereços e comportamento do Chat iguais

**Scale/Scope**: 1 página removida, 2 arquivos de aplicação e 3 de teste alterados

## Constitution Check

*GATE: avaliado antes da pesquisa e reavaliado depois do desenho, com o mesmo resultado.*

| Princípio | Avaliação |
|---|---|
| I. Execução de SQL segura | Não afetado. |
| II. IA mediada por ferramentas | Não afetado; abrir o Chat não chama a IA. |
| III. Clean Architecture | Backend não muda. |
| IV. Abstrações de provedor | Não afetado. |
| V. Testes | Testes de navegação, login e criação de conta atualizados. |
| VI. Self-hosted e segredos | Guardas de acesso não mudam; `/` continua protegido. |
| VII. Assíncrono e resiliente | Não afetado. |
| VIII. Observabilidade | Não afetado. |
| IX. Custos de IA | Não afetado; nenhuma chamada nova ao provedor. |
| X. Incremental e simples | Um redirecionamento e remoção de código. |

**Gates**: aprovados, sem violações. Revisão de segurança dedicada não se aplica. OpenAPI não muda.

## Project Structure

### Documentation (this feature)

```text
specs/008-chat-as-home/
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
├── pages/Home/HomePage.jsx              # remover
├── app/router.jsx                       # `/` redireciona para `/chat`
├── components/Layout/Sidebar.jsx        # remover Início, Chat em primeiro
├── app/guards.test.jsx                  # menu, ordem e destino `/chat`
├── pages/Login/LoginPage.test.jsx       # destino `/chat`
└── pages/Setup/SetupPage.test.jsx       # destino `/chat`, sem saudação

Directory.Build.props, docker-compose.yml, web/package.json, web/package-lock.json,
web/vite.config.js, web/Dockerfile, src/QueryAI.Api/Dockerfile   # versão 0.8.0
```

**Structure Decision**: estrutura existente; nenhuma pasta nova.

## Complexity Tracking

Sem violações.
