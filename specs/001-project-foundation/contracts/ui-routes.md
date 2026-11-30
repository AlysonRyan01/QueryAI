# Contract: Rotas da Aplicação Web

| Rota | Acesso | Conteúdo |
|---|---|---|
| `/primeiro-acesso` | público, só enquanto não houver conta | Formulário de criação da conta única (nome, e-mail, senha, confirmação); ao concluir, entra e vai para `/` |
| `/login` | público, só depois que a conta existir | Formulário de e-mail/senha; mensagens para `invalid_credentials`, `account_locked` (com tempo restante), `rate_limited` e `https_required` |
| `/trocar-senha` | autenticado | Troca da própria senha; acessível pelo menu do usuário e por Configurações |
| `/` | autenticado | Início (dashboard) — estado vazio: "Suas consultas recentes aparecerão aqui" |
| `/conexoes` | autenticado | Substituída pelas [rotas de conexões](../../002-database-connections/contracts/ui-routes.md) |
| `/chat` | autenticado | Estado vazio (etapa futura) |
| `/historico` | autenticado | Estado vazio (etapa futura) |
| `/configuracoes` | autenticado | Dados da conta (nome, e-mail) e atalho para trocar a senha |
| `*` | — | Página "não encontrada" |

**Regras de navegação**

- Sem sessão e sem conta (`GET /api/setup/status` → `accountExists: false`) → qualquer rota,
  inclusive `/login`, redireciona para `/primeiro-acesso`.
- Sem sessão e com conta → redireciona para `/login?redirect=<rota>`; `/primeiro-acesso`
  redireciona para `/login`.
- Com sessão, `/login` e `/primeiro-acesso` redirecionam para `/`.
- O layout tem uma barra lateral recolhível (menu hambúrguer abaixo de 768 px, utilizável a partir de 360 px), a
  versão da aplicação e da API no rodapé da barra e o menu do usuário (trocar senha, sair).
- Todas as requisições exibem estado de carregamento; erros mostram a mensagem em pt-BR e o
  `traceId` para suporte.
