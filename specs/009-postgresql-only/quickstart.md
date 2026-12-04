# Quickstart: validar o projeto somente com PostgreSQL

## Verificações automatizadas

```bash
cd web && npm test && npm run lint && npm run build
dotnet test QueryAI.slnx
```

Sem o SDK .NET 10 local, ver [research.md](research.md). Esperado: tudo passa, sem avisos novos e sem
nenhum servidor SQL Server.

```bash
git grep -niE 'sql ?server|sqlserver|mssql|SqlClient' -- . ':!specs' ':!**/Migrations/**'
```

Esperado: só o aviso de atualização em `docs/installation.md`, o histórico de emendas da constituição
e o teste da migration.

## Atualização

Em uma instância descartável na versão anterior, cadastrar uma conexão de cada tipo, atualizar e
conferir [data-model.md](data-model.md). Reiniciar a API não deve apagar mais nada.

## Cenários na interface

Telas esperadas em [contracts/ui-routes.md](contracts/ui-routes.md).

1. Cadastrar, testar, editar e remover uma conexão PostgreSQL.
2. Conexão antiga abre estrutura, consulta e chat sem recadastro.
3. Rodapé com 0.9.0 para web e API.

Antes de atualizar uma instância real: backup do banco e `QUERYAI_VERSION=0.9.0` no `.env`.
