# Feature Specification: Base do Projeto (Fundação da Instância QueryAI)

**Feature Branch**: `001-project-foundation`

**Created**: 2026-11-16

**Status**: Draft

**Input**: User description: "base do projeto, src em .NET em camadas e o web em react puro com js"

## Clarifications

### Session 2026-11-16

- Q: O banco interno da aplicação deve rodar dentro do pacote de instalação ou ser um banco que o cliente já tem? → A: Apenas banco incluído no pacote; o operador cuida do volume de dados e do backup.
- Q: Quem cuida do HTTPS quando a instância roda no ambiente do cliente? → A: O cliente coloca um proxy com HTTPS na frente da instância; o pacote documenta isso e marca os cookies de sessão como "somente HTTPS".
- Q: Os eventos de segurança devem poder ser consultados pela interface nesta etapa? → A: Não agora; os eventos são gravados e emitidos nos logs, e a tela de consulta fica para uma etapa futura.
- Q: Como deve ser criada a conta de acesso de uma instância recém-instalada? → A: ~~E-mail e senha definidos pelo operador no arquivo de variáveis de ambiente da instalação~~ (substituída na sessão 2026-11-26: a conta é criada pela interface).

### Session 2026-11-26

- Mudança de escopo: a instância passa a ser de **usuário único**. Não há cadastro de outros usuários, papéis (Administrador/Analista) nem área administrativa separada. A conta única é criada pela configuração do operador e tem acesso a todas as funcionalidades. A antiga User Story 3 (gestão de usuários e papéis) foi removida.
- Mudança de escopo: a conta única **não é mais criada pelo arquivo de variáveis de ambiente**. Enquanto não existir conta, a aplicação web mostra a página de criação de conta; depois de criada, essa página deixa de existir e o acesso segue para o login ou, com sessão ativa, para o Início. Não há mais troca de senha obrigatória no primeiro login, porque a senha já é escolhida pelo próprio usuário.

### Session 2026-11-30

- Mudança de requisito: deixa de existir o tamanho mínimo de 12 caracteres para a senha da conta. Ela só precisa ser informada e ter no máximo 128 caracteres.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Subir uma instância funcional com um único comando (Priority: P1)

O operador (responsável técnico pela instalação) obtém o pacote de distribuição do QueryAI,
preenche as configurações obrigatórias (segredos e senhas) e inicia a instância com um único
comando. Ao final, a aplicação web abre no navegador, o serviço reporta estar saudável e o banco
interno da aplicação está criado e atualizado, sem nenhum passo manual adicional.

**Why this priority**: é a fundação sobre a qual todas as demais funcionalidades serão entregues.
Sem uma instância que sobe de forma confiável e reproduzível, nenhuma outra etapa pode ser
desenvolvida, testada ou entregue.

**Independent Test**: em uma máquina limpa com apenas o runtime de contêineres instalado, seguir o
guia de instalação, iniciar a instância e verificar que a página inicial carrega e que o
indicador de saúde responde como saudável.

**Acceptance Scenarios**:

1. **Given** uma máquina limpa com as configurações obrigatórias preenchidas, **When** o operador
   inicia a instância, **Then** a aplicação web fica acessível e o indicador de saúde informa
   "saudável" em até 3 minutos.
2. **Given** uma configuração obrigatória ausente (ex.: senha do banco interno), **When** o
   operador inicia a instância, **Then** a inicialização é interrompida com mensagem clara
   indicando qual configuração está faltando, e nenhum valor padrão inseguro é usado.
3. **Given** uma instância já em execução com dados, **When** o operador a reinicia ou atualiza
   para uma versão mais nova, **Then** a estrutura interna é atualizada automaticamente e nenhum
   dado existente é perdido.
4. **Given** a instância em execução, **When** o banco interno fica indisponível, **Then** o
   indicador de saúde passa a informar "não saudável" identificando a dependência com falha.

---

### User Story 2 - Criação da conta, acesso e navegação pela aplicação (Priority: P2)

Ao abrir uma instância recém-instalada, o usuário vê a página de criação de conta, informa nome,
e-mail e senha (com confirmação) e, ao concluir, já entra na aplicação. A partir daí a página de
criação deixa de estar disponível: quem abre a aplicação vai para o login ou, com sessão ativa,
direto para o Início. O layout principal tem navegação para as áreas do produto: Início
(dashboard), Conexões, Chat, Histórico e Configurações. As áreas ainda não implementadas exibem um
estado vazio informativo.

**Why this priority**: o produto manipula acesso a bancos de dados; nenhuma tela pode ficar
acessível sem autenticação, mesmo com um único usuário. O layout e a navegação estabelecem a
experiência (BI + chat) sobre a qual as próximas funcionalidades se encaixam.

**Independent Test**: com a instância recém-instalada, abrir a aplicação, criar a conta, navegar
por todas as áreas e sair; abrir a aplicação de novo e confirmar que aparece o login (e não a
criação de conta) e que nenhuma área é acessível sem login.

**Acceptance Scenarios**:

1. **Given** uma instância sem conta, **When** qualquer pessoa abre a aplicação, **Then** vê a
   página de criação de conta, e nenhuma outra área ou operação fica acessível.
2. **Given** a página de criação de conta, **When** o usuário informa nome, e-mail válido e senha
   que atende à política, com confirmação igual, **Then** a conta é criada, o usuário entra
   autenticado e é levado ao Início.
3. **Given** uma conta já existente, **When** alguém abre a aplicação ou tenta criar outra conta
   por qualquer meio, **Then** a criação é recusada pelo servidor e a pessoa vai para o login (ou
   para o Início, se já tiver sessão ativa).
4. **Given** um visitante não autenticado em instância com conta, **When** ele tenta acessar
   qualquer área ou operação da aplicação, **Then** é redirecionado ao login e nenhuma informação
   é exposta.
5. **Given** o usuário autenticado, **When** ele navega pelo menu, **Then** todas as áreas
   (Início, Conexões, Chat, Histórico, Configurações) abrem sem erro, com estado vazio quando
   ainda não há conteúdo.
6. **Given** credenciais incorretas repetidas, **When** o limite de tentativas é atingido,
   **Then** novas tentativas são temporariamente bloqueadas.
7. **Given** o usuário autenticado, **When** ele sai da aplicação ou a sessão expira, **Then** o
   acesso às áreas protegidas exige novo login.

---

### Edge Cases

- Instância iniciada com segredo/senha obrigatória vazia ou com valor de exemplo: a inicialização
  falha com mensagem explícita.
- Banco interno ainda não disponível no momento da inicialização: a aplicação aguarda/tenta
  novamente por um período limitado antes de falhar com mensagem clara.
- Duas réplicas iniciando ao mesmo tempo: a atualização da estrutura interna é aplicada uma única
  vez, sem corrupção.
- Duas pessoas enviando a criação de conta ao mesmo tempo: apenas a primeira é aceita; a outra
  recebe aviso de que a conta já existe e é levada ao login.
- Instância recém-instalada exposta na rede antes da criação da conta: quem abrir primeiro cria a
  conta. O guia de instalação MUST orientar o operador a criar a conta logo após iniciar a
  instância, antes de liberar o acesso externo.
- Usuário esqueceu a senha: o operador ativa a opção de redefinição de conta na configuração e
  reinicia a instância; a conta é removida, as sessões abertas são encerradas e a página de
  criação de conta volta a aparecer. Conexões e demais dados da instância são mantidos. Com a
  opção desativada, nada muda.
- Senha que não atende à política de senhas (FR-012) ou confirmação diferente na criação de conta:
  a criação é recusada com mensagem clara.
- Erros inesperados no servidor: o usuário vê mensagem amigável com um identificador de
  rastreamento; detalhes internos nunca são exibidos.
- Instância acessada por HTTP simples (sem o proxy com HTTPS) fora do modo de desenvolvimento: o
  login não é concluído e o usuário vê aviso de que a instância exige HTTPS.
- Aplicação acessada em telas pequenas: o layout permanece utilizável (menu recolhível).

## Requirements *(mandatory)*

### Functional Requirements

**Instalação e operação**

- **FR-001**: O sistema MUST ser distribuído de forma que o operador inicie a instância completa
  (aplicação web, serviço de backend e banco interno) com um único comando. O banco interno é
  sempre o incluído no pacote; o uso de um banco interno externo fornecido pelo cliente não é
  suportado nesta versão.
- **FR-001a**: Os dados do banco interno MUST ser mantidos em armazenamento persistente separado
  dos contêineres, sobrevivendo a reinício, remoção e atualização dos contêineres.
- **FR-002**: O sistema MUST ler toda configuração de ambiente (segredos, senhas, endereços) de
  configuração fornecida pelo operador, e MUST recusar iniciar
  quando uma configuração obrigatória estiver ausente ou com valor de exemplo.
- **FR-003**: O sistema MUST criar e atualizar automaticamente a estrutura do banco interno na
  inicialização, de forma idempotente e sem perda de dados entre versões.
- **FR-004**: O sistema MUST expor indicadores de "vivo" e "pronto" que reflitam o estado das
  dependências essenciais (no mínimo, o banco interno).
- **FR-005**: O sistema MUST exibir a versão instalada (na aplicação web e no serviço).
- **FR-006**: O sistema MUST registrar logs estruturados de cada requisição com identificador de
  correlação, sem registrar senhas, tokens ou segredos.
- **FR-007**: O sistema MUST retornar erros em formato padronizado contendo um identificador de
  rastreamento, sem expor detalhes internos.
- **FR-008**: O serviço de backend MUST publicar documentação navegável de suas operações.
- **FR-008a**: O HTTPS MUST ser feito por um proxy reverso do cliente, posicionado na frente da
  instância; o pacote não gerencia certificados. A instância MUST confiar nas informações de
  origem e protocolo encaminhadas apenas por proxies configurados pelo operador, e o guia de
  instalação MUST incluir um exemplo de configuração de proxy com HTTPS.
- **FR-009**: Componentes auxiliares opcionais (cache, observabilidade) MUST poder ficar
  desligados sem impedir o funcionamento desta etapa.

**Conta única, autenticação e sessão**

- **FR-010**: A instância MUST ter no máximo uma conta de acesso, criada pela própria aplicação
  web. Enquanto não existir conta, a aplicação MUST exibir a página de criação de conta (nome,
  e-mail, senha e confirmação da senha) no lugar de qualquer outra tela; ao criar a conta, o
  usuário MUST entrar autenticado e ser levado ao Início.
- **FR-010a**: O sistema MUST informar à aplicação web, sem autenticação, apenas se a conta já
  existe, para decidir entre a página de criação e o login; nenhum outro dado da conta é exposto.
- **FR-010b**: O serviço de backend MUST recusar a criação de conta quando já existir uma,
  inclusive em requisições simultâneas, e MUST NOT oferecer cadastro de outros usuários, papéis ou
  qualquer forma de criar uma segunda conta.
- **FR-010c**: O operador MUST poder ativar, pela configuração, a redefinição da conta na
  inicialização; com a opção ativa, a conta é removida, todas as sessões são encerradas e a página
  de criação de conta volta a aparecer, preservando os demais dados da instância.
- **FR-010d**: A criação de conta MUST ter o mesmo limite de tentativas por origem que o login.
- **FR-011**: Todas as telas e operações, exceto criação de conta (enquanto não houver conta),
  verificação de existência da conta, login, indicadores de saúde e versão, MUST exigir a conta
  autenticada.
- **FR-012**: O sistema MUST exigir uma senha não vazia, com no máximo 128 caracteres e sem tamanho
  mínimo, e armazená-la apenas de forma irreversível (hash forte com salt).
- **FR-013**: O sistema MUST bloquear temporariamente o login após 5 tentativas incorretas
  consecutivas (bloqueio de 15 minutos).
- **FR-014**: Sessões MUST expirar após 8 horas de inatividade e MUST poder ser encerradas pelo
  usuário (logout).
- **FR-014a**: Fora do modo de desenvolvimento, os cookies de sessão MUST ser marcados como
  "somente HTTPS" e inacessíveis a scripts da página; acessar a instância por HTTP simples
  impede o login, e a tela de login MUST exibir um aviso claro de que é necessário HTTPS.
- **FR-015**: O usuário MUST poder trocar a própria senha informando a senha atual.
- **FR-020**: O sistema MUST registrar eventos de segurança (login com sucesso/falha, bloqueio,
  troca de senha, criação da conta, tentativa recusada de criar conta e redefinição da conta pelo
  operador) com data/hora e origem, gravando-os de forma persistente e também
  emitindo-os no log estruturado. Nesta etapa não há tela para consultar esses eventos.

**Interface**

- **FR-021**: A aplicação web MUST apresentar um layout com navegação para Início, Conexões, Chat,
  Histórico e Configurações, exibindo estado vazio informativo nas áreas ainda não implementadas.
- **FR-022**: A interface MUST ser limpa, minimalista e utilizável em telas a partir de 360 px de
  largura.
- **FR-023**: A interface MUST exibir mensagens de erro amigáveis em português e estados de
  carregamento para operações em andamento.

### Key Entities

- **Conta**: a única pessoa que usa a instância. Atributos: nome, e-mail, tentativas falhas e
  bloqueio até, datas de criação e último acesso.
- **Evento de Auditoria de Segurança**: registro imutável de um evento de segurança. Atributos:
  tipo, data/hora, origem da requisição (ou "configuração do operador" para a redefinição da
  conta na inicialização).
- **Configuração da Instância**: valores fornecidos pelo operador na inicialização (não editáveis
  pela interface nesta etapa).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Um operador sem conhecimento prévio do produto consegue instalar e acessar a
  instância seguindo apenas o guia de instalação em até 15 minutos.
- **SC-002**: A partir do comando de inicialização em máquina com imagens já baixadas, a
  aplicação fica utilizável em até 3 minutos.
- **SC-003**: Atualizar a instância para uma nova versão preserva 100% da conta e dos dados
  existentes.
- **SC-004**: 100% das telas e operações protegidas recusam acesso sem autenticação (verificado
  por testes automatizados).
- **SC-005**: Criar a conta em uma instância recém-instalada leva menos de 1 minuto, e recuperar
  o acesso após perder a senha leva menos de 5 minutos usando apenas a configuração da instância.
- **SC-006**: As telas da aplicação carregam e respondem à navegação em menos de 2 segundos em
  rede local.
- **SC-007**: Nenhum segredo, senha ou token aparece em logs, respostas de erro ou no código
  versionado (verificado por inspeção automatizada).

## Assumptions

- **Restrições técnicas definidas pela constituição e pelo pedido**: backend em .NET separado em
  camadas (Domain, Application, Infrastructure, Api) e aplicação web em React com JavaScript puro
  (sem TypeScript), distribuídos como contêineres; esses detalhes pertencem ao plano técnico.
- Escopo desta etapa: fundação (instalação, operação, autenticação da conta única e layout).
  Conexões com bancos externos, agente de IA, execução de SQL, chat funcional, histórico e
  escolha do modelo de IA ficam para etapas seguintes; as áreas correspondentes aparecem apenas
  como navegação com estado vazio.
- **Usuário único**: cada instância é usada por uma só pessoa. Não há papéis, cadastro de
  usuários nem permissões entre usuários; a conta tem acesso a tudo.
- Autenticação local por e-mail e senha; SSO/LDAP e recuperação de senha por e-mail ficam fora do
  escopo (a recuperação é feita pelo operador, redefinindo a conta via configuração).
- A conta é criada pela página de primeiro acesso. O risco de alguém criar a conta antes do dono
  em uma instância recém-exposta é aceito e mitigado pela orientação do guia de instalação (criar
  a conta antes de liberar o acesso externo); um código de instalação exigido na criação fica para
  uma etapa futura, se necessário.
- A interface é exclusivamente em português do Brasil nesta etapa.
- A tela de consulta da auditoria de segurança fica para uma etapa futura; até lá, os eventos
  ficam disponíveis no banco interno e nos logs.
- A stack de observabilidade e o cache são opcionais e podem ser habilitados em etapas futuras;
  nesta etapa basta log estruturado na saída padrão.
- Operadores têm um ambiente com runtime de contêineres e acesso às imagens de distribuição.
- Backup e restauração do armazenamento persistente do banco interno são responsabilidade do
  operador; o guia de instalação MUST documentar onde os dados ficam e como fazer o backup.
