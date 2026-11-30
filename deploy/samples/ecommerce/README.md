# Banco de exemplo: e-commerce

PostgreSQL com um modelo de loja virtual e dados fictícios, para testar o QueryAI.

## Subir

A instância do QueryAI precisa já ter sido iniciada, porque o banco de exemplo entra na rede dela.

```bash
cp .env.example .env
```

Preencha as duas senhas do `.env` (por exemplo, com `openssl rand -hex 16`) e rode, nesta pasta:

```bash
docker compose up -d --wait
```

## Conectar

| Campo | Pelo QueryAI | Pelo seu computador |
|---|---|---|
| Endereço | `ecommerce-db` | `localhost` |
| Porta | `5432` | `5433` |
| Banco | `ecommerce` | `ecommerce` |
| Usuário | `loja_leitura` | `loja_leitura` ou `loja_admin` |
| Senha | `ECOMMERCE_READER_PASSWORD` | a do usuário escolhido, no `.env` |
| Conexão criptografada | desmarcada | desligada |

## Modelo (schema `loja`)

| Tabela ou visão | Conteúdo |
|---|---|
| `categorias` | Categorias de produtos |
| `produtos` | Preço, estoque e se está ativo |
| `clientes` | Nome, e-mail, cidade e estado |
| `pedidos` | Cliente, situação e data |
| `itens_pedido` | Produtos, quantidade e preço de cada pedido |
| `pagamentos` | Método, valor e data dos pedidos pagos |
| `resumo_pedidos` (visão) | Total e quantidade de itens por pedido |

## Recriar ou remover

Os scripts de `init/` só rodam quando o volume está vazio. Para recriar os dados do zero (apaga o
banco de exemplo):

```bash
docker compose down -v
docker compose up -d --wait
```
