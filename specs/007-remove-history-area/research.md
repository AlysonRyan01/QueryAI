# Research: Remover a Área de Histórico

Não há incógnitas técnicas. Decisões:

## Endereço antigo

- **Decision**: apagar a rota; `/historico` cai na rota genérica `*`.
- **Rationale**: a página nunca teve conteúdo, então não há favorito útil a preservar. A rota
  genérica já fica atrás das guardas de acesso.
- **Alternatives considered**: redirecionar para `/chat` (código permanente para um endereço sem
  uso).

## Testes que usavam `/historico`

- **Decision**: os testes de guarda e de retorno do login que usam `/historico` ficam como estão; um
  teste novo confirma que o endereço mostra "Página não encontrada".
- **Rationale**: eles cobrem os casos de borda da spec para o endereço antigo (sem conta, sem sessão
  e retorno do login).

## Versão

- **Decision**: 0.7.0.
- **Rationale**: segue a prática do projeto de uma versão menor por feature; antes da 1.0, remover
  uma área da interface cabe em versão menor.
- **Alternatives considered**: manter 0.6.0 (deixaria duas interfaces diferentes com a mesma versão).

## Especificações anteriores

- **Decision**: não reescrever as specs 001, 004 e 006; o contrato de rotas desta feature registra a
  substituição.
- **Rationale**: elas são o registro do que foi decidido em cada etapa.
