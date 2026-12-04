# Validação: Chat como Página Inicial (2026-12-04)

## Automatizada

| Verificação | Resultado |
|---|---|
| Testes novos antes da mudança | 6 falhas esperadas |
| `npm test` em `web/` | 180 testes passando (linha de base: 178) |
| `npm run lint`, formatação e `npm run build` | sem erros |
| `dotnet build QueryAI.slnx` (contêiner do SDK 10, sobre cópia do projeto) | 0 avisos, 0 erros |
| `dotnet test` | não executado; o backend só mudou o número da versão |

## Cenários do quickstart

Conferidos no Chrome sem interface, em 1280 px e 360 px, com a build local da web e uma API
simulada.

| Cenário | Resultado |
|---|---|
| 1. `/` abre o Chat | aprovado (API simulada) |
| 2. Menu em ordem, com Chat destacado | aprovado (API simulada) |
| 3. Destino depois de entrar, com e sem página pedida | aprovado (API simulada) |
| 4. "Voltar" do navegador sem vai e volta | aprovado (API simulada) |
| 5. Conversa salva pelo endereço | **pendente** na instância real |
| 6. "Voltar ao início" leva ao Chat | aprovado (API simulada) |
| 7. Orientação sem conexão | aprovado (API simulada); cadastro a 1 clique |
| 8. Versão 0.8.0 no rodapé para web e API | **pendente** na instância real |

## Instância real (0.8.0)

Atualizada com autorização do usuário, depois de um backup do banco.

| Verificação | Resultado |
|---|---|
| `web` e `api` saudáveis na versão 0.8.0 | aprovado |
| API informa 0.8.0 e o pacote da web contém 0.8.0 | aprovado |
| Conversas preservadas (SC-004) | 2 antes e 2 depois |
| Erros no log da API logo após a subida | nenhum encontrado |
| Cenários 5 e 8 na interface | aguardam conferência do usuário |
