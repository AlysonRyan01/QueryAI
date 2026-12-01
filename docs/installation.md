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

### Estrutura e escopo de consulta (PostgreSQL)

Nas conexões PostgreSQL, o botão **Estrutura** mostra os schemas, tabelas, visões e colunas que o
usuário da conexão pode ler.

- O QueryAI consulta **apenas o catálogo** do banco, em transação somente leitura e com limite de
  60 segundos. Nenhum dado das tabelas é lido.
- O banco é lido na primeira abertura e quando você clica em **Atualizar**. Entre uma leitura e
  outra a tela mostra a cópia guardada na instância.
- Marque **Bloquear** nas tabelas, visões ou colunas que não poderão ser consultadas. Tudo o que não
  estiver bloqueado é consultável, inclusive o que surgir depois.
- **Renomear no banco um item bloqueado o libera**: ele passa a ser um item novo. Confira o resumo
  mostrado após cada atualização, que lista os bloqueios descartados.
- **Bloquear uma tabela não bloqueia as visões que a usam.** Uma visão que expõe uma coluna
  bloqueada continua consultável: bloqueie a visão também.
- Bloquear não altera nada no banco externo. Para restringir o acesso no próprio banco, use as
  permissões do usuário da conexão.
- Alterar endereço, porta, banco ou usuário de uma conexão marca a estrutura como desatualizada até
  a próxima atualização.

SQL Server permite cadastrar e testar conexões, sem leitura de estrutura nesta versão.

### Consultas (PostgreSQL)

O botão **Consultar** abre uma tela para escrever um comando SQL de leitura e ver o resultado.

**Crie um usuário somente leitura.** A execução é recusada quando o usuário da conexão é
superusuário, pode criar bancos, papéis, schemas ou objetos, ou pode inserir, alterar, apagar ou
esvaziar alguma tabela ou visão. Exemplo, para o schema `loja`:

```sql
CREATE ROLE queryai_leitura LOGIN PASSWORD 'troque-esta-senha';
GRANT CONNECT ON DATABASE loja TO queryai_leitura;
GRANT USAGE ON SCHEMA loja TO queryai_leitura;
GRANT SELECT ON ALL TABLES IN SCHEMA loja TO queryai_leitura;
```

Até o PostgreSQL 14, todo usuário pode criar objetos no schema `public`. Nesse caso, rode também
`REVOKE CREATE ON SCHEMA public FROM PUBLIC;`.

**Limites**

| Item | Limite |
|---|---|
| Tempo de execução no banco | 30 segundos |
| Linhas mostradas | 1.000 |
| Tamanho do resultado | 5 MB |
| Caracteres por célula | 10.000 |
| Tamanho do comando | 20.000 caracteres |

Resultados maiores são cortados, com aviso. O botão **Cancelar**, ou sair da tela, interrompe a
consulta no banco.

**O que é aceito**

Um único `SELECT`, incluindo `WITH`, `UNION`, `INTERSECT`, `EXCEPT`, `VALUES`, subconsultas,
junções, agrupamentos e janelas, com funções comuns de agregação, texto, números, datas e JSON.

**O que é recusado**

- Qualquer comando que altere dados ou estrutura, mais de um comando, `SELECT ... INTO` e
  `FOR UPDATE`/`FOR SHARE`.
- Tabela sem o schema (escreva `loja.clientes`) e referência `schema.tabela.coluna` (use um
  apelido).
- Funções fora da lista permitida, funções no `FROM`, parâmetros como `$1`, `TABLESAMPLE`,
  `current_user` e semelhantes.
- Tipos como `regclass`, tipos e operadores de outros schemas e lista de apelidos de colunas em
  tabela (`t AS x(a, b)`).
- Tabelas e colunas bloqueadas, itens fora da estrutura, como os catálogos e as partições, e o
  mesmo apelido para tabelas diferentes.
- Em uma tabela com coluna bloqueada: `*`, `apelido.*`, linha inteira, `NATURAL JOIN` e `USING` com
  a coluna bloqueada. Liste as colunas desejadas. A regra é conservadora e pode pedir que você
  qualifique um nome com o apelido da tabela.
- As tabelas internas do próprio QueryAI.

**Limitações**

- **Visões liberadas podem expor itens bloqueados** e executam o que estiver definido nelas, com as
  permissões do dono. A tela avisa quando há bloqueios e visões liberadas: bloqueie também as visões
  que não devem ser consultadas.
- Em tabelas com herança (`INHERITS`), consultar a tabela mãe inclui as linhas das filhas, mesmo que
  a filha ou uma coluna dela esteja bloqueada: bloqueie também na tabela mãe.
- Agrupar pela chave primária não libera as demais colunas da tabela: inclua no `GROUP BY` todas as
  colunas selecionadas que não estão em uma agregação.
- Colunas de sistema (`ctid`, `xmin`) não estão disponíveis.
- Visões e políticas que chamam funções que dependem do `search_path` podem falhar, porque a sessão
  usa apenas `pg_catalog`.
- Se a estrutura de uma tabela usada mudou no banco, a consulta é recusada até você clicar em
  **Atualizar** na tela de estrutura.

**Registro**

Cada tentativa fica gravada em `query_records` no banco interno, com o texto do comando, a situação,
a duração e a quantidade de linhas. Os resultados e as mensagens de erro do banco não são gravados.
O texto do comando também aparece nos logs da API: **não escreva senhas nem dados pessoais dentro do
SQL**.

### Chat (perguntas em português)

Na aba **Chat**, escolha uma conexão PostgreSQL e converse. A IA escreve o SQL, ele é executado com
as mesmas proteções do SQL escrito por você, e a resposta traz uma explicação em texto, a tabela
logo abaixo e o SQL recolhido, tudo de uma vez quando a resposta fica pronta. **Enter** envia e
**Shift+Enter** quebra a linha. A tela **Consultar** continua para SQL escrito à mão. Sem chave
configurada, o restante da aplicação funciona normalmente.

**Conversas**

- Complementos como “e só os de São Paulo?” funcionam: a IA recebe as perguntas e os SQL das até 10
  trocas anteriores que deram resultado e que ainda passam pelos bloqueios atuais. Ela não recebe os
  resultados nem as explicações anteriores.
- As conversas ficam salvas no banco interno, com perguntas, SQL e explicações. **As tabelas não são
  salvas**: ao reabrir, use **Mostrar resultado**, que executa o SQL de novo. Os dados podem ter
  mudado.
- **As explicações salvas podem citar valores das suas tabelas.** Apagar a conversa remove os textos;
  os registros de perguntas e execuções permanecem.
- Um bloqueio novo vale nas próximas perguntas e ao mostrar um resultado, mas não apaga textos já
  salvos.
- O chat só responde sobre os dados da conexão. Quem classifica o assunto é o modelo, que pode errar.

**Configurar**

1. Crie uma conta e uma chave no [OpenRouter](https://openrouter.ai), de preferência com um limite
   de crédito baixo na própria chave.
2. Grave a chave no `.env` em `QUERYAI_OPENROUTER_API_KEY` e rode `docker compose up -d`. Não a
   compartilhe nem a coloque no repositório.
3. Em **Configurações**, busque um modelo, adicione-o e, se quiser, marque o padrão. Só aparecem
   modelos com uso de ferramentas. Os marcados como **sem formato garantido** falham mais.

O contêiner `api` precisa de saída HTTPS para `openrouter.ai`.

**O que é enviado**

Para escrever o SQL: a pergunta, como você escrever, as perguntas e os SQL anteriores usados como
contexto e os nomes das tabelas e visões liberadas. Das tabelas que a IA pedir, também os nomes e
tipos das colunas liberadas. Nessa etapa nenhum dado das tabelas é enviado.

Para escrever a explicação: a pergunta, o SQL, os nomes das colunas do resultado e **até 50 linhas do
resultado**, com 500 caracteres por célula e 20.000 no total. Para que nenhuma linha saia do
servidor, desligue **Explicar resultados** no chat; a escolha fica salva.

Nunca são enviados mensagens de erro do banco, itens bloqueados, endereço, usuário ou senha do
banco. Visões liberadas podem mostrar itens bloqueados, e esses valores podem ir na explicação.
**Não escreva dados pessoais na pergunta.**

**Coleta de dados pelos provedores**

Por padrão, a instância só usa provedores que declaram não coletar nem treinar com o que recebem. A
declaração é do provedor; a instância não tem como verificá-la. **Com a coleta permitida e a
explicação ligada, linhas dos seus resultados podem ser guardadas e usadas em treinamento.**

Muitos modelos gratuitos só funcionam permitindo a coleta. Para isso, defina
`QUERYAI_AI_ALLOW_DATA_COLLECTION=true`. **Com essa opção, suas perguntas e os nomes das tabelas e
colunas podem ser guardados e usados em treinamento.** A tela avisa enquanto ela estiver ligada.

**Limites e custos**

| Variável | Padrão | Significado |
|---|---|---|
| `QUERYAI_AI_QUESTIONS_PER_MINUTE` | 10 | perguntas por minuto |
| `QUERYAI_AI_QUESTIONS_PER_DAY` | 200 | perguntas por dia (UTC) |
| `QUERYAI_AI_MAX_CONTEXT_CHARS` | 60000 | tamanho máximo da estrutura enviada |
| `QUERYAI_AI_MAX_OUTPUT_TOKENS` | 8000 | tokens de resposta por chamada |
| `QUERYAI_AI_MAX_TOOL_ROUNDS` | 3 | pedidos de colunas por pergunta |

Cada pergunta faz de duas a cinco chamadas com os padrões (a última é a explicação), com até 60
segundos para o SQL e 60 para a explicação. O custo informado pelo provedor aparece em cada resposta,
no total da conversa e em **Configurações**, em créditos do OpenRouter.
Modelos gratuitos têm limites de uso próprios do provedor, contados por **chamada**: na consulta
feita em 2026-11-30, 50 por dia para contas com menos de 10 créditos comprados, o que dá cerca de 16
perguntas por dia, ou cerca de 12 com a explicação ligada. **Cancelar** interrompe a espera; alguns
provedores continuam gerando e cobram a resposta inteira. O consumo de perguntas interrompidas pode
não ser informado.

**Registro**

Cada pergunta fica em `question_records`, com o texto, o modelo, o desfecho, o SQL gerado, o consumo
e o custo. Os resultados não são gravados. O texto da pergunta não vai para os logs; o SQL gerado
vai.

**A IA erra.** Confira o SQL mostrado antes de confiar no resultado. Ela não conhece as chaves
estrangeiras e deduz as junções pelos nomes.

**Riscos aceitos nesta versão**

- A opção **Conexão criptografada** criptografa o tráfego, mas **não verifica o certificado** do
  servidor. Quem conseguir interceptar a rede entre a instância e o banco pode se passar por ele e
  obter a senha. Mantenha esse trecho em uma rede confiável.
- É possível cadastrar o próprio banco interno da instância. Isso expõe os dados dela a quem usar
  essa conexão.

## 7. Onde ficam os dados e como fazer backup

Todos os dados da instância (conta, auditoria, conexões, estrutura, modelos e registros de consultas e perguntas) ficam no banco interno, no volume Docker **`queryai_queryai-db-data`**. O backup é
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
- Cada consulta gera um log `Statement finished ...` com a situação e o texto do comando, sem os
  resultados. As verificações feitas no catálogo do banco externo aparecem como
  `Catalog check finished ...`.
- Cada pergunta gera um log `Question finished ...` com modelo, desfecho, consumo e o SQL gerado,
  sem o texto da pergunta.
- Senhas, hashes, a chave do OpenRouter e outros segredos da instância nunca são registrados.

| Sintoma | Causa provável |
|---|---|
| `api` reinicia com "A variável de ambiente X é obrigatória" | Variável ausente ou com `change-me` no `.env` |
| `api` reinicia com "QUERYAI_ENCRYPTION_KEY deve conter 32 bytes em Base64" | Chave incompleta ou em outro formato; gere com `openssl rand -base64 32` |
| Teste de conexão diz que a senha salva não pode ser lida | A `QUERYAI_ENCRYPTION_KEY` mudou; restaure a anterior ou edite a conexão informando a senha |
| "O banco interno não ficou disponível em 60 segundos" | Serviço `db` parado, ou `POSTGRES_*` divergente do volume existente |
| Login mostra "Esta instância exige HTTPS" | Acesso direto por HTTP; use o proxy HTTPS (ou a opção de avaliação local) |
| Conta bloqueada | 5 senhas erradas seguidas: aguarde 15 minutos (ou redefina a conta, seção 4) |
| A página "Criar conta" aparece de novo | `QUERYAI_RESET_ACCOUNT=true` ficou ativo no `.env`; volte para `false` |
