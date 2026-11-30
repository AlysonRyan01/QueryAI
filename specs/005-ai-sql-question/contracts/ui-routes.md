# Contrato de interface: Pergunta em Linguagem Natural

Sem rotas novas.

## `/conexoes/:id/consulta`

Painel "Perguntar", acima do campo de SQL:

- campo **Pergunta** (até 2.000 caracteres), seletor **Modelo** com o padrão escolhido, botões
  **Perguntar** e **Cancelar**; Ctrl/Cmd+Enter pergunta;
- aviso fixo: "A pergunta, como você escrever, e os nomes das tabelas e colunas liberadas são
  enviados ao OpenRouter e ao provedor do modelo.";
- com a coleta de dados permitida pelo operador, aviso destacado: "A coleta de dados está permitida:
  o provedor pode guardar o que for enviado e usar em treinamento.";
- sem chave: explica que o operador precisa configurar `QUERYAI_OPENROUTER_API_KEY`; sem modelo:
  link para Configurações. A execução de SQL continua disponível.

Fluxo: "Consultando a IA..." → com SQL, ele preenche o campo **Consulta SQL**, é executado e o
resultado, a recusa ou a falha aparecem como hoje → modelo, tokens e custo abaixo do painel. Sem
resposta, mostra a explicação como texto simples. Em falha, mensagem do código e, quando houver, o
horário para tentar de novo ou o link (estrutura ou configurações).

Cancelar interrompe a fase atual e nada é executado depois. Sair da tela cancela. Perguntar limpa o
resultado anterior.

## `/configuracoes`

Seção "Inteligência artificial":

- situação da chave (configurada ou não), sem mostrá-la;
- lista de modelos com o padrão marcado, ações **Tornar padrão** e **Remover**;
- busca no catálogo com nome, identificador e preço por milhão de tokens (US$), ação **Adicionar**;
  modelos sem saída estruturada aparecem como "sem formato garantido", na busca e na lista;
- o mesmo aviso de coleta de dados, quando permitida;
- uso de hoje e do mês (UTC): perguntas, tokens e custo em créditos do OpenRouter; limites.

Todas as mensagens em português, com estados de carregamento e uso a partir de 360 px.
