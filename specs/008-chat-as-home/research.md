# Research: Chat como Página Inicial

Não há incógnitas técnicas. Decisões:

## Endereço principal

- **Decision**: `/` redireciona para `/chat`, substituindo a entrada no histórico do navegador.
- **Rationale**: mantém um só endereço para o Chat, então o destaque do menu e os endereços das
  conversas continuam como estão. Substituir a entrada evita o vai e volta do botão "voltar".
- **Alternatives considered**: mostrar o Chat também em `/` (dois endereços para a mesma tela, com
  tratamento extra no menu); mover o Chat para `/` (quebraria os endereços das conversas salvas).

## Destinos após entrar

- **Decision**: login, criação de conta, troca de senha e "voltar ao início" continuam apontando para
  `/`.
- **Rationale**: o redirecionamento resolve todos num único lugar.
- **Alternatives considered**: trocar cada destino para `/chat` (mais arquivos, mesmo resultado).

## Orientação na primeira tela

- **Decision**: nenhuma mudança no Chat.
- **Rationale**: ele já avisa quando a IA não está configurada, quando falta modelo (com atalho para
  Configurações) e quando falta conexão (com atalho para nova conexão). Isso atende FR-006 e SC-003:
  quando outro aviso vem antes, o cadastro fica a 2 cliques pelo menu Conexões.

## Versão

- **Decision**: 0.8.0.
- **Rationale**: uma versão menor por feature, como nas anteriores.
