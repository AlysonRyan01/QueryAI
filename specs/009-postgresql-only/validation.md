# Validação: Somente PostgreSQL (2026-12-04)

| Verificação | Resultado |
|---|---|
| `npm test`, `npm run lint` e `npm run build` em `web/` | 179 testes passando; sem erros |
| `dotnet build QueryAI.slnx` (SDK 10 em contêiner) | 0 avisos, 0 erros |
| Testes de unidade e arquitetura | 715 passando (142 domínio, 227 aplicação, 337 infraestrutura, 9 arquitetura) |
| Migration | criada pela ferramenta; snapshot sem mudança de esquema |
| Busca por menções | restam o aviso de atualização, o histórico da constituição e dois testes que garantem a ausência |
| **Testes de integração** | **não executados**, interrompidos a pedido do usuário por demora |
| Cenários do quickstart e instância real | **não executados** |

Sem os testes de integração, não estão comprovados: a recusa de `"SqlServer"` com 400
(`UnsupportedDatabaseKindTests`), a migration (`SqlServerRemovalMigrationTests`), SC-003 e SC-004.

## Linha de base interrompida (antes da mudança)

Os quatro projetos de unidade e arquitetura passaram. Na integração, até a interrupção, havia 5
falhas, todas em testes sensíveis a tempo ou concorrência:
`ChatFlowTests.Cancelling_during_the_explanation_keeps_the_result`,
`LargeStructureTests.A_thousand_tables_are_browsable_within_10_seconds`,
`QuestionUsageTests.Simultaneous_questions_never_pass_the_limit`,
`QueryExecutionTests.Slow_statements_are_interrupted_after_30_seconds` e
`QueryExecutionTests.Results_are_cut_at_1000_rows`. A causa não foi investigada.

## Migration única (2026-12-04)

As migrations foram substituídas por `InitialCreate`, mantendo à mão o índice
`ux_users_single_account`. O esquema gerado pelo conjunto antigo e pelo novo, aplicado em um
PostgreSQL descartável e comparado por `pg_dump` sem considerar a ordem das colunas, é idêntico.
Saíram o teste da migration de remoção e os quatro testes de atualização entre migrations antigas.

Execução curta depois da migration única: build sem avisos, 715 testes de unidade e arquitetura e os
6 testes de integração de `MigrationTests` e `UnsupportedDatabaseKindTests` passando, incluindo a
recusa de uma segunda conta pelo banco e de `"SqlServer"` com 400. O restante da integração continua
sem execução.
