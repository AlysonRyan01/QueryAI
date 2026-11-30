INSERT INTO loja.categorias (nome) VALUES
    ('Eletrônicos'),
    ('Casa e Cozinha'),
    ('Livros'),
    ('Esporte e Lazer'),
    ('Moda');

INSERT INTO loja.produtos (categoria_id, nome, preco, estoque, ativo) VALUES
    (1, 'Fone de ouvido Bluetooth', 189.90, 0, true),
    (1, 'Teclado mecânico', 259.00, 17, true),
    (1, 'Mouse sem fio', 89.90, 34, true),
    (1, 'Monitor 24 polegadas', 799.00, 51, true),
    (1, 'Carregador USB-C 65W', 129.90, 68, true),
    (1, 'Caixa de som portátil', 219.00, 85, true),
    (2, 'Cafeteira elétrica', 169.90, 102, true),
    (2, 'Jogo de panelas 5 peças', 329.00, 119, true),
    (2, 'Liquidificador 900W', 149.90, 16, true),
    (2, 'Garrafa térmica 1L', 79.90, 33, true),
    (2, 'Air fryer 4L', 379.00, 50, true),
    (2, 'Conjunto de facas', 119.90, 67, true),
    (3, 'Introdução a Banco de Dados', 98.00, 84, false),
    (3, 'SQL na Prática', 74.50, 101, true),
    (3, 'Arquitetura de Software', 112.00, 118, true),
    (3, 'Ficção: A Última Estação', 49.90, 15, true),
    (3, 'Finanças para Iniciantes', 39.90, 32, true),
    (3, 'Culinária do Dia a Dia', 59.90, 49, true),
    (4, 'Bola de futebol', 99.90, 66, true),
    (4, 'Tapete de yoga', 69.90, 83, true),
    (4, 'Halteres 5kg (par)', 139.00, 100, true),
    (4, 'Barraca para 4 pessoas', 449.00, 117, true),
    (4, 'Mochila de trilha 40L', 229.90, 14, true),
    (4, 'Bicicleta aro 29', 1499.00, 31, true),
    (5, 'Camiseta básica', 39.90, 48, true),
    (5, 'Calça jeans', 139.90, 65, false),
    (5, 'Tênis casual', 199.90, 82, true),
    (5, 'Jaqueta corta-vento', 179.00, 99, true),
    (5, 'Boné ajustável', 44.90, 116, true),
    (5, 'Meias (kit com 6)', 34.90, 13, true);

INSERT INTO loja.clientes (nome, email, cidade, estado, cadastrado_em) VALUES
    ('Ana Silva', 'ana.silva@example.com', 'São Paulo', 'SP', '2025-01-01'),
    ('Bruno Silva', 'bruno.silva@example.com', 'Belo Horizonte', 'MG', '2025-02-06'),
    ('Carla Silva', 'carla.silva@example.com', 'Porto Alegre', 'RS', '2025-03-11'),
    ('Diego Silva', 'diego.silva@example.com', 'Fortaleza', 'CE', '2025-04-16'),
    ('Elisa Silva', 'elisa.silva@example.com', 'Campinas', 'SP', '2025-05-21'),
    ('Fábio Silva', 'fabio.silva@example.com', 'Curitiba', 'PR', '2025-06-26'),
    ('Gabriela Silva', 'gabriela.silva@example.com', 'Salvador', 'BA', '2025-07-03'),
    ('Heitor Silva', 'heitor.silva@example.com', 'Goiânia', 'GO', '2025-08-08'),
    ('Isabela Silva', 'isabela.silva@example.com', 'Rio de Janeiro', 'RJ', '2025-09-13'),
    ('João Silva', 'joao.silva@example.com', 'Florianópolis', 'SC', '2025-10-18'),
    ('Ana Souza', 'ana.souza@example.com', 'Recife', 'PE', '2025-11-23'),
    ('Bruno Souza', 'bruno.souza@example.com', 'São Paulo', 'SP', '2025-12-28'),
    ('Carla Souza', 'carla.souza@example.com', 'Belo Horizonte', 'MG', '2025-01-05'),
    ('Diego Souza', 'diego.souza@example.com', 'Porto Alegre', 'RS', '2025-02-10'),
    ('Elisa Souza', 'elisa.souza@example.com', 'Fortaleza', 'CE', '2025-03-15'),
    ('Fábio Souza', 'fabio.souza@example.com', 'Campinas', 'SP', '2025-04-20'),
    ('Gabriela Souza', 'gabriela.souza@example.com', 'Curitiba', 'PR', '2025-05-25'),
    ('Heitor Souza', 'heitor.souza@example.com', 'Salvador', 'BA', '2025-06-02'),
    ('Isabela Souza', 'isabela.souza@example.com', 'Goiânia', 'GO', '2025-07-07'),
    ('João Souza', 'joao.souza@example.com', 'Rio de Janeiro', 'RJ', '2025-08-12'),
    ('Ana Oliveira', 'ana.oliveira@example.com', 'Florianópolis', 'SC', '2025-09-17'),
    ('Bruno Oliveira', 'bruno.oliveira@example.com', 'Recife', 'PE', '2025-10-22'),
    ('Carla Oliveira', 'carla.oliveira@example.com', 'São Paulo', 'SP', '2025-11-27'),
    ('Diego Oliveira', 'diego.oliveira@example.com', 'Belo Horizonte', 'MG', '2025-12-04'),
    ('Elisa Oliveira', 'elisa.oliveira@example.com', 'Porto Alegre', 'RS', '2025-01-09'),
    ('Fábio Oliveira', 'fabio.oliveira@example.com', 'Fortaleza', 'CE', '2025-02-14'),
    ('Gabriela Oliveira', 'gabriela.oliveira@example.com', 'Campinas', 'SP', '2025-03-19'),
    ('Heitor Oliveira', 'heitor.oliveira@example.com', 'Curitiba', 'PR', '2025-04-24'),
    ('Isabela Oliveira', 'isabela.oliveira@example.com', 'Salvador', 'BA', '2025-05-01'),
    ('João Oliveira', 'joao.oliveira@example.com', 'Goiânia', 'GO', '2025-06-06'),
    ('Ana Santos', 'ana.santos@example.com', 'Rio de Janeiro', 'RJ', '2025-07-11'),
    ('Bruno Santos', 'bruno.santos@example.com', 'Florianópolis', 'SC', '2025-08-16'),
    ('Carla Santos', 'carla.santos@example.com', 'Recife', 'PE', '2025-09-21'),
    ('Diego Santos', 'diego.santos@example.com', 'São Paulo', 'SP', '2025-10-26'),
    ('Elisa Santos', 'elisa.santos@example.com', 'Belo Horizonte', 'MG', '2025-11-03'),
    ('Fábio Santos', 'fabio.santos@example.com', 'Porto Alegre', 'RS', '2025-12-08'),
    ('Gabriela Santos', 'gabriela.santos@example.com', 'Fortaleza', 'CE', '2025-01-13'),
    ('Heitor Santos', 'heitor.santos@example.com', 'Campinas', 'SP', '2025-02-18'),
    ('Isabela Santos', 'isabela.santos@example.com', 'Curitiba', 'PR', '2025-03-23'),
    ('João Santos', 'joao.santos@example.com', 'Salvador', 'BA', '2025-04-28'),
    ('Ana Pereira', 'ana.pereira@example.com', 'Goiânia', 'GO', '2025-05-05'),
    ('Bruno Pereira', 'bruno.pereira@example.com', 'Rio de Janeiro', 'RJ', '2025-06-10'),
    ('Carla Pereira', 'carla.pereira@example.com', 'Florianópolis', 'SC', '2025-07-15'),
    ('Diego Pereira', 'diego.pereira@example.com', 'Recife', 'PE', '2025-08-20'),
    ('Elisa Pereira', 'elisa.pereira@example.com', 'São Paulo', 'SP', '2025-09-25'),
    ('Fábio Pereira', 'fabio.pereira@example.com', 'Belo Horizonte', 'MG', '2025-10-02'),
    ('Gabriela Pereira', 'gabriela.pereira@example.com', 'Porto Alegre', 'RS', '2025-11-07'),
    ('Heitor Pereira', 'heitor.pereira@example.com', 'Fortaleza', 'CE', '2025-12-12'),
    ('Isabela Pereira', 'isabela.pereira@example.com', 'Campinas', 'SP', '2025-01-17'),
    ('João Pereira', 'joao.pereira@example.com', 'Curitiba', 'PR', '2025-02-22');

INSERT INTO loja.pedidos (cliente_id, status, criado_em)
SELECT (n * 7) % 50 + 1,
       CASE
           WHEN n % 20 = 0 THEN 'cancelado'
           WHEN n % 20 = 1 OR n > 296 THEN 'aguardando_pagamento'
           WHEN n > 280 THEN 'enviado'
           ELSE 'entregue'
       END,
       timestamp '2026-01-01 08:00' + n * interval '26 hours 30 minutes'
FROM generate_series(1, 300) AS n
ORDER BY n;

INSERT INTO loja.itens_pedido (pedido_id, produto_id, quantidade, preco_unitario)
SELECT p.id,
       pr.id,
       1 + (p.id + item) % 3,
       pr.preco
FROM loja.pedidos p
CROSS JOIN LATERAL generate_series(0, p.id % 4) AS item
JOIN loja.produtos pr ON pr.id = (p.id * 11 + item * 7) % 30 + 1;

INSERT INTO loja.pagamentos (pedido_id, metodo, valor, pago_em)
SELECT p.id,
       (ARRAY['pix', 'cartao_credito', 'boleto'])[p.id % 3 + 1],
       sum(i.quantidade * i.preco_unitario),
       p.criado_em + interval '2 hours'
FROM loja.pedidos p
JOIN loja.itens_pedido i ON i.pedido_id = p.id
WHERE p.status IN ('enviado', 'entregue')
GROUP BY p.id
ORDER BY p.id;
