# Validação: Remover a Área de Histórico (2026-12-04)

## Automatizada

| Verificação | Resultado |
|---|---|
| Testes novos antes da mudança | 2 falhas esperadas em `guards.test.jsx` |
| `npm test` em `web/` | 178 testes passando (linha de base: 178) |
| `npm run lint` e `npm run build` | sem erros |
| `dotnet build QueryAI.slnx` (contêiner do SDK 10, sobre cópia do projeto) | 0 avisos, 0 erros |
| `dotnet test` | não executado; o backend só mudou o número da versão |

## Cenários do quickstart

Conferidos no Chrome sem interface, em 1280 px e 360 px, com a build local da web e uma API
simulada. A instância isolada com a API real não subiu por falta de espaço em disco.

| Cenário | Resultado |
|---|---|
| 1. Menu com quatro itens | aprovado (API simulada) |
| 2. `/historico` com sessão | aprovado (API simulada) |
| 3. `/historico` sem sessão e depois do login | aprovado (API simulada) |
| 4. Reabrir, continuar e apagar conversa antiga | **pendente** |
| 5. Versão 0.7.0 no rodapé para web e API | **pendente** na instância real |
| 6. Nenhuma menção a Histórico como área | aprovado (`web/src` só cita no teste que garante a ausência) |

**Atenção para o cenário 5**: um `.env` com `QUERYAI_VERSION` definido prevalece sobre o padrão
0.7.0 do `docker-compose.yml`.
