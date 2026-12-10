# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users
Pessoas de negócio que não escrevem SQL e precisam de respostas a partir de dados de bancos da própria organização. Administradores gerenciam os usuários e o acesso.

## Product Purpose
QueryAI permite consultar bancos de dados conectados a partir da interface web, com autenticação, controle de acesso por papel (administrador e usuário) e auditoria de eventos de segurança. O front já tem as telas Chat, Conexões e Histórico; a API hoje cobre autenticação e gestão de usuários.

## Positioning
Self-hosted: roda no servidor da própria organização via Docker, e os dados permanecem sob o controle dela.

## Operating Context
Instalação com Docker Compose (banco PostgreSQL, API em .NET e front em React servido por nginx). Acesso por sessão com cookie, HTTPS em produção. O administrador inicial é criado na primeira execução e precisa trocar a senha no primeiro login.

## Capabilities and Constraints
- Login, logout, troca de senha obrigatória e sessão com expiração deslizante.
- Gestão de usuários restrita a administradores: criar, editar, ativar, desativar e redefinir senha.
- Interface em português.
- Chat, Conexões e Histórico ainda não têm endpoints na API. Seu comportamento está em aberto.

## Brand Commitments
Nome QueryAI. Idioma da interface: português. Não há logo, paleta ou voz de marca definidas.

## Evidence on Hand
Sem depoimentos, clientes, métricas ou casos de uso reais. Não inventar.

## Product Principles
- Os dados e a infraestrutura pertencem a quem instala.
- Quem não sabe SQL deve conseguir chegar à resposta sem fricção.
- Segurança e auditoria fazem parte da experiência, não um adendo.
- Mostrar apenas o que o produto realmente faz hoje.

## Accessibility & Inclusion
Sem padrão formal exigido. Seguir boas práticas básicas de contraste e uso por teclado.
