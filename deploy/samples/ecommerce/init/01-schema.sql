CREATE SCHEMA loja;

CREATE TABLE loja.categorias (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    nome text NOT NULL UNIQUE
);

CREATE TABLE loja.produtos (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    categoria_id integer NOT NULL REFERENCES loja.categorias (id),
    nome text NOT NULL UNIQUE,
    preco numeric(10, 2) NOT NULL CHECK (preco > 0),
    estoque integer NOT NULL CHECK (estoque >= 0),
    ativo boolean NOT NULL DEFAULT true
);

CREATE TABLE loja.clientes (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    nome text NOT NULL,
    email text NOT NULL UNIQUE,
    cidade text NOT NULL,
    estado char(2) NOT NULL,
    cadastrado_em date NOT NULL
);

CREATE TABLE loja.pedidos (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    cliente_id integer NOT NULL REFERENCES loja.clientes (id),
    status text NOT NULL CHECK (status IN ('aguardando_pagamento', 'enviado', 'entregue', 'cancelado')),
    criado_em timestamp NOT NULL
);

CREATE TABLE loja.itens_pedido (
    pedido_id integer NOT NULL REFERENCES loja.pedidos (id),
    produto_id integer NOT NULL REFERENCES loja.produtos (id),
    quantidade integer NOT NULL CHECK (quantidade > 0),
    preco_unitario numeric(10, 2) NOT NULL CHECK (preco_unitario > 0),
    PRIMARY KEY (pedido_id, produto_id)
);

CREATE TABLE loja.pagamentos (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    pedido_id integer NOT NULL UNIQUE REFERENCES loja.pedidos (id),
    metodo text NOT NULL CHECK (metodo IN ('pix', 'cartao_credito', 'boleto')),
    valor numeric(12, 2) NOT NULL CHECK (valor > 0),
    pago_em timestamp NOT NULL
);

CREATE INDEX pedidos_cliente_id_idx ON loja.pedidos (cliente_id);
CREATE INDEX pedidos_criado_em_idx ON loja.pedidos (criado_em);
CREATE INDEX itens_pedido_produto_id_idx ON loja.itens_pedido (produto_id);

CREATE VIEW loja.resumo_pedidos AS
SELECT p.id AS pedido_id,
       p.criado_em,
       p.status,
       c.id AS cliente_id,
       c.nome AS cliente,
       sum(i.quantidade) AS quantidade_itens,
       sum(i.quantidade * i.preco_unitario) AS total
FROM loja.pedidos p
JOIN loja.clientes c ON c.id = p.cliente_id
JOIN loja.itens_pedido i ON i.pedido_id = p.id
GROUP BY p.id, c.id;
