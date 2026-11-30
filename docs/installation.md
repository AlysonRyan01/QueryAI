# Guia de instalação — QueryAI (self-hosted)

Este guia é para o **operador**: a pessoa responsável por instalar e manter a instância do
QueryAI. Cada instalação é usada por **uma única pessoa**: há uma só conta, criada pela própria
aplicação web no primeiro acesso.

## 1. Pré-requisitos

- Servidor Linux (amd64) com **Docker 24+** e **Docker Compose v2**.
- 2 vCPU, 2 GB de RAM e 10 GB de disco livres (mínimo para esta versão).
- Um **proxy reverso com HTTPS** (Caddy, nginx, Traefik, load balancer corporativo etc.).
  A instância **não** gerencia certificados; veja a seção 5.

## 2. Configurar

```bash
cp .env.example .env
```

Edite o `.env` e preencha **obrigatoriamente**:

| Variável | O que colocar |
|---|---|
| `POSTGRES_PASSWORD` | Senha forte e aleatória do banco interno (`openssl rand -base64 32`) |
| `QUERYAI_ENCRYPTION_KEY` | Chave que criptografa as senhas das conexões: 32 bytes em Base64, gerados com `openssl rand -base64 32` |

Valores vazios ou iguais a `change-me` impedem a inicialização, e a mensagem informa qual variável
está faltando. A lista completa de variáveis está em
[`specs/001-project-foundation/contracts/environment.md`](../specs/001-project-foundation/contracts/environment.md)
e, para a chave de criptografia, em
[`specs/002-database-connections/contracts/environment.md`](../specs/002-database-connections/contracts/environment.md).

> **Guarde uma cópia da `QUERYAI_ENCRYPTION_KEY` fora do servidor, separada do backup do banco.**
> Se ela for perdida ou trocada, a instância continua funcionando, mas o teste das conexões passa a
> informar que a senha salva não pode ser lida: edite cada conexão e informe a senha de novo.

> O `.env` contém segredos: restrinja as permissões (`chmod 600 .env`) e não o versione.

## 3. Subir a instância

```bash
docker compose up -d
docker compose ps        # db, api e web devem ficar "healthy" (até ~3 minutos)
```

Verifique:

```bash
curl -s http://localhost:8080/health/ready   # {"status":"Healthy","checks":[{"name":"database",...}]}
curl -s http://localhost:8080/api/version    # {"version":"..."}
```

Na primeira inicialização, a API:

1. espera o banco ficar disponível (até 60 s);
2. cria/atualiza a estrutura do banco automaticamente.

O banco interno também publica a porta `5432`, **somente em `127.0.0.1`**: dá para acessá-lo com
um cliente SQL no próprio servidor (usuário, banco e senha são os `POSTGRES_*` do `.env`), mas não
pela rede. Se essa porta já estiver em uso no servidor, altere o primeiro `5432` da linha `ports`
do serviço `db` no `docker-compose.yml`.

## 4. Primeiro acesso (criar a conta)

Acesse o endereço HTTPS configurado no seu proxy. Enquanto não existir conta, a aplicação mostra
a página **Criar conta**: informe nome, e-mail e senha (não há tamanho mínimo, mas use uma senha longa: ela é a única proteção da instância). Ao concluir,
você já entra na aplicação. A partir daí a página de criação deixa de existir e o acesso é pelo
login.

> **Crie a conta logo após subir a instância, antes de liberar o acesso externo.** Enquanto não
> houver conta, quem abrir a aplicação primeiro consegue criá-la.

### Esqueci a senha

Não há recuperação por e-mail. Para recuperar o acesso:

1. defina `QUERYAI_RESET_ACCOUNT=true` no `.env` e rode `docker compose up -d`;
2. a conta é removida, as sessões abertas são encerradas e a página **Criar conta** volta a
   aparecer (conexões e demais dados da instância são mantidos);
3. volte `QUERYAI_RESET_ACCOUNT=false` e rode `docker compose up -d` de novo;
4. crie a conta novamente pela aplicação.

Enquanto a opção estiver `true`, **toda** reinicialização remove a conta, e a API registra um
aviso a cada inicialização.

### Avaliação local sem HTTPS

Para testar na própria máquina, sem proxy, defina `QUERYAI_ALLOW_INSECURE_HTTP=true` e acesse
`http://localhost:8080`. **Nunca use isso em produção**: a API registra um aviso a cada
inicialização enquanto a opção estiver ativa.

## 5. HTTPS (obrigatório em produção)

O cookie de sessão só é enviado por HTTPS. Coloque um proxy com certificado na frente da porta
`QUERYAI_HTTP_PORT` (padrão 8080), enviando o header `X-Forwarded-Proto: https`:

- [Caddy](../deploy/examples/Caddyfile) (certificado automático)
- [nginx](../deploy/examples/nginx-https.conf) (certificado da organização)

Garanta que a porta 8080 só seja acessível pelo proxy (firewall). Se o proxy roda fora do
servidor do Docker e você quer o IP real dos usuários nos registros de auditoria, inclua o IP do
proxy em `QUERYAI_TRUSTED_PROXIES`.

## 6. Conexões com bancos de dados

Na área **Conexões** é possível cadastrar bancos **PostgreSQL** e **SQL Server**, testar, editar e
remover. Antes de cadastrar:

- **Libere a rede** do container `api` até o endereço e a porta de cada banco.
- Crie no banco externo um **usuário somente leitura** e use-o na conexão. Nesta versão isso é uma
  orientação: a aplicação ainda não verifica as permissões do usuário.
- Instâncias nomeadas do SQL Server (`servidor\instancia`) não são aceitas: informe a porta TCP.

A senha é guardada criptografada, nunca volta a ser exibida e precisa ser informada em toda edição.

**Riscos aceitos nesta versão**

- A opção **Conexão criptografada** criptografa o tráfego, mas **não verifica o certificado** do
  servidor. Quem conseguir interceptar a rede entre a instância e o banco pode se passar por ele e
  obter a senha. Mantenha esse trecho em uma rede confiável.
- É possível cadastrar o próprio banco interno da instância. Isso expõe os dados dela a quem usar
  essa conexão.

## 7. Onde ficam os dados e como fazer backup

Todos os dados da instância (conta, auditoria e conexões) ficam no banco interno, no volume Docker **`queryai_queryai-db-data`**. O backup é
responsabilidade do operador.

**Backup** (recomendado: diário, guardado fora do servidor):

```bash
docker compose exec -T db sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc' > queryai-$(date +%F).dump
```

**Restauração** (em uma instância parada ou nova):

```bash
docker compose up -d db
docker compose exec -T db sh -c 'pg_restore -U "$POSTGRES_USER" -d "$POSTGRES_DB" --clean --if-exists' < queryai-AAAA-MM-DD.dump
docker compose up -d
```

> `docker compose down` preserva o volume. **`docker compose down -v` apaga todos os dados.**

## 8. Atualizar para uma nova versão

**Vindo da versão 0.1.0**: antes de atualizar, acrescente `QUERYAI_ENCRYPTION_KEY` ao `.env`
(seção 2). Sem ela a nova versão não sobe.

```bash
# 1. faça backup (seção 7)
# 2. ajuste QUERYAI_VERSION no .env para a nova versão
docker compose pull      # ou: docker compose build
docker compose up -d
```

A estrutura do banco é atualizada automaticamente na inicialização, sem perda de dados. Rodar
mais de uma réplica da API ao mesmo tempo é seguro: a atualização é aplicada uma única vez.

## 9. Logs e diagnóstico

```bash
docker compose logs -f api     # logs estruturados em JSON (um evento por linha)
```

- Erros exibidos na interface trazem um **código de rastreamento** (`traceId`), que pode ser
  buscado nos logs.
- Eventos de segurança (criação e redefinição da conta, logins, bloqueios, troca de senha, criação,
  edição e remoção de conexões) aparecem nos logs como
  `Security event ...` e ficam gravados na tabela `security_audit_events`.
- Senhas, hashes e segredos nunca são registrados.

| Sintoma | Causa provável |
|---|---|
| `api` reinicia com "A variável de ambiente X é obrigatória" | Variável ausente ou com `change-me` no `.env` |
| `api` reinicia com "QUERYAI_ENCRYPTION_KEY deve conter 32 bytes em Base64" | Chave incompleta ou em outro formato; gere com `openssl rand -base64 32` |
| Teste de conexão diz que a senha salva não pode ser lida | A `QUERYAI_ENCRYPTION_KEY` mudou; restaure a anterior ou edite a conexão informando a senha |
| "O banco interno não ficou disponível em 60 segundos" | Serviço `db` parado, ou `POSTGRES_*` divergente do volume existente |
| Login mostra "Esta instância exige HTTPS" | Acesso direto por HTTP; use o proxy HTTPS (ou a opção de avaliação local) |
| Conta bloqueada | 5 senhas erradas seguidas: aguarde 15 minutos (ou redefina a conta, seção 4) |
| A página "Criar conta" aparece de novo | `QUERYAI_RESET_ACCOUNT=true` ficou ativo no `.env`; volte para `false` |
