# Implementation Plan: Conexões com Bancos de Dados

**Branch**: `002-database-connections` | **Date**: 2026-11-30 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/002-database-connections/spec.md`

## Summary

MVP de conexões: a conta da instância cadastra, testa, lista, edita e remove conexões PostgreSQL e
SQL Server. A `Application` ganha uma abstração de provedor de banco, implementada na
`Infrastructure` com Npgsql e SqlClient; o teste apenas abre a conexão. As senhas são
criptografadas com AES-256-GCM usando uma chave do operador e nunca voltam a sair. Decisões em
[research.md](./research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (backend); JavaScript ES2023 + JSX, React 19 (frontend)

**Primary Dependencies**: as da feature 001, mais `Microsoft.Data.SqlClient` 7.1.2; Npgsql 10 já
presente

**Storage**: PostgreSQL 17 interno (uma tabela nova)

**Testing**: xUnit v3, Shouldly, NSubstitute, Testcontainers.PostgreSql e Testcontainers.MsSql,
WebApplicationFactory, NetArchTest.Rules; Vitest + React Testing Library

**Target Platform**: contêineres Linux amd64, navegadores modernos

**Project Type**: aplicação web (API + SPA) self-hosted

**Performance Goals**: teste de conexão ≤ 15 s em 100% dos casos (SC-002)

**Constraints**: senha nunca em respostas, erros ou logs; nenhuma consulta em bancos externos;
certificado do servidor externo não é verificado

**Scale/Scope**: uma conta; dezenas de conexões; 3 telas; 7 operações de API

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Princípio | Avaliação | Status |
|---|---|---|
| I. SQL seguro | Nenhuma consulta é executada: o teste só abre a conexão (R6). A exigência de credencial somente leitura é orientada na tela e deve ser garantida pela feature de consultas antes de executar | ✅ N/A |
| II. IA mediada | Sem IA | ✅ N/A |
| III. Clean Architecture | Serviços chamados direto pelos endpoints, um tipo por arquivo, pastas padronizadas | ✅ |
| IV. Extensibilidade | `IDatabaseProvider` por tipo de banco, hoje com a conexão | ✅ |
| V. Testes | Domínio, serviços, integração com PostgreSQL e SQL Server reais (inclui timeout) e vazamento de senha | ✅ |
| VI. Usuário único e segredos | Tudo exige a conta; senha cifrada com chave do operador, decifrada só ao conectar; FluentValidation | ✅ |
| VII. Async/cancelável | `CancellationToken` até o driver, prazo explícito, sem retry em operação interativa | ✅ |
| VIII. Observabilidade | Log estruturado do resultado do teste, sem credenciais | ✅ |
| IX. Custos de IA | Sem IA | ✅ N/A |
| X. Incremental/simplicidade | Escopo reduzido ao mínimo utilizável | ✅ |
| Distribuição self-hosted | Migration aditiva automática; nova variável obrigatória documentada | ✅ |
| Quality gates | OpenAPI atualizado; revisão de segurança (credenciais) antes do merge | ✅ |

**Adiado**: os bancos de exemplo no compose de desenvolvimento, citados nas restrições da
constituição, ficam para a feature de consultas.

**Risco aceito na spec**: sem verificação de certificado, um interceptador ativo na rede pode obter a
senha da conexão.

**Pós-design (Fase 1)**: reavaliado; sem violações. Complexity Tracking não é necessário.

## Project Structure

### Documentation (this feature)

```text
specs/002-database-connections/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── openapi.yaml
│   ├── environment.md
│   └── ui-routes.md
├── checklists/requirements.md
└── tasks.md
```

### Source Code (repository root)

```text
src/
├── QueryAI.Domain/
│   ├── Connections/       # Entities/ Enums/ Errors/ Models/
│   └── Auditing/          # novos SecurityEventType
├── QueryAI.Application/
│   ├── Abstractions/
│   │   ├── Databases/     # Interfaces/IDatabaseProvider
│   │   ├── Persistence/   # Interfaces/IDatabaseConnectionRepository
│   │   └── Security/      # Interfaces/ICredentialProtector
│   └── Connections/       # Services/ Requests/ Validations/ Dtos/
├── QueryAI.Infrastructure/
│   ├── Databases/         # Services/ (provedores)
│   ├── Security/          # Services/CredentialProtector, Settings/
│   └── Persistence/       # Configurations/ Repositories/ Migrations/
└── QueryAI.Api/
    ├── Endpoints/         # ConnectionEndpoints
    ├── Setup/             # registro da chave
    └── Validations/       # validador da chave

tests/
├── QueryAI.Domain.Tests/Connections/
├── QueryAI.Application.Tests/Connections/
└── QueryAI.Api.IntegrationTests/Connections/

web/src/
├── api/connections.js
├── components/            # Select, Checkbox, TextArea
└── pages/Connections/     # lista, formulário, confirmação de remoção
```

**Structure Decision**: mantém a solução da feature 001, com um contexto novo `Connections` e a pasta
`Databases` para os provedores.

## Complexity Tracking

Nenhuma violação a justificar.
