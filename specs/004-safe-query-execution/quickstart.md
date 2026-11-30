# Quickstart / Validação: Execução Segura de Consultas

Contratos: [openapi.yaml](./contracts/openapi.yaml), [ui-routes.md](./contracts/ui-routes.md).
Dados: [data-model.md](./data-model.md).

## Pré-requisitos

- Instância no ar (`docker compose up -d --build`) e o
  [banco de e-commerce](../../deploy/samples/ecommerce/README.md) cadastrado com `loja_leitura`,
  com a estrutura lida.

## 1. Executar (US1)

Em "Consultar":

```sql
SELECT c.nome, count(*) AS pedidos
FROM loja.clientes c
JOIN loja.pedidos p ON p.cliente_id = c.id
GROUP BY c.nome
ORDER BY pedidos DESC
LIMIT 5
```

Resultado com duas colunas e cinco linhas. Também verificar:

| Consulta | Esperado |
|---|---|
| `DELETE FROM loja.pagamentos` | recusada, somente leitura |
| `SELECT 1; SELECT 2` | recusada, um comando por vez |
| `SELECT * FROM clientes` | recusada, informe o schema |
| `SELECT pg_catalog.pg_sleep(1)` | recusada, função não permitida |
| `SELECT i.* FROM loja.itens_pedido i CROSS JOIN loja.itens_pedido j` | 1.000 linhas e aviso de corte |
| produto cartesiano grande com agregação | interrompida em 30 s |

## 2. Escopo (US2)

1. Bloquear `loja.clientes.email`. Recusadas: `SELECT email FROM loja.clientes`,
   `SELECT * FROM loja.clientes`, `SELECT c FROM loja.clientes c`, filtro e ordenação por `email`.
   Aceita: `SELECT nome FROM loja.clientes`.
2. `SELECT * FROM pg_catalog.pg_class` → fora da estrutura.
3. Conexão com `loja_admin` → recusada, usuário com permissão de escrita.
4. No banco, adicionar uma coluna a `loja.produtos`: consulta a `produtos` recusada até atualizar a
   estrutura.
5. Conexão apontando para o banco interno (`db`) → recusada.

## 3. Cancelar e visões (US3)

1. Executar uma consulta lenta e cancelar: no banco,
   `SELECT query FROM pg_stat_activity WHERE state = 'active'` não a mostra após 2 s (SC-003).
2. Com `email` bloqueada, as telas avisam sobre `resumo_pedidos`.

## 4. Registro, atualização e testes

- Cada tentativa acima aparece em `query_records`, sem dados de resultado (SC-004):
  `docker compose exec db sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "select status, rejection_code, row_count, left(statement, 60) from query_records order by created_at_utc"'`
- Atualizar da versão anterior preserva conta, conexões, estrutura e bloqueios (SC-007).
- `dotnet test QueryAI.slnx` e `cd web && npm test && npm run lint && npm run build`.
