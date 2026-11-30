# Quickstart / Validação: Estrutura do Banco e Escopo de Consulta

Contratos: [openapi.yaml](./contracts/openapi.yaml), [ui-routes.md](./contracts/ui-routes.md).
Dados: [data-model.md](./data-model.md).

## Pré-requisitos

- Instância no ar: `docker compose up -d --build`.
- Banco de exemplo de e-commerce no ar e cadastrado como conexão, com o usuário `loja_leitura` e
  criptografia desmarcada: [instruções](../../deploy/samples/ecommerce/README.md).

## 1. Ver a estrutura (US1)

1. Na conexão, abrir "Estrutura": a leitura acontece sozinha e mostra o schema `loja` com 6 tabelas
   e a visão `resumo_pedidos`; abrir `clientes` mostra colunas e tipos.
2. `docker compose stop` no banco de exemplo e reabrir: a cópia e a data continuam visíveis;
   "Atualizar" informa o servidor inalcançável. Subir o banco de novo.
3. Em uma conexão SQL Server não existe o link "Estrutura".

## 2. Definir o escopo (US2)

1. Bloquear `pagamentos` e a coluna `clientes.email`; recarregar: bloqueios mantidos.
2. Bloquear e liberar `clientes`: `email` continua bloqueada.
3. Buscar "email": aparece `clientes` aberta com a coluna. Da busca ao bloqueio, menos de 1 minuto
   (SC-002).

## 3. Atualizar (US3)

Como `loja_admin`, no banco de exemplo:

```sql
CREATE TABLE loja.cupons (id integer, codigo text);
ALTER TABLE loja.clientes RENAME COLUMN email TO contato;
```

"Atualizar": `cupons` aparece liberada, `contato` aparece liberada e o resumo informa o bloqueio
descartado de `loja.clientes.email`; `pagamentos` continua bloqueada. Alterar o endereço da conexão
faz a tela avisar que a estrutura está desatualizada. Para voltar ao estado original, recrie o banco
de exemplo.

## 4. Permissões, registro e limites

- Revogar `SELECT` de uma tabela de `loja_leitura` e atualizar: ela some (SC-004).
- `docker compose logs api` mostra uma linha por leitura com conexão, usuário, duração, quantidades
  e resultado, e nenhuma senha.
- Um banco com 1.000 tabelas fica navegável em até 10 s (SC-001).

## 5. Atualização e testes

- Atualizar uma instância da versão anterior preserva conta e conexões (SC-005).
- `dotnet test QueryAI.slnx` e `cd web && npm test && npm run lint && npm run build`.
