# Security Review: 002-database-connections

**Date**: 2026-11-30 · **Scope**: armazenamento e uso das senhas de conexão, acesso aos endpoints
novos, conexões de saída para endereços informados pelo usuário · **Gate**: constituição, "Fluxo de
Desenvolvimento e Quality Gates"

**Método**: revisão manual do código da feature mais testes automatizados e de ponta a ponta. O
comando `/security-review` não estava disponível na sessão; não houve revisão independente.

## Corrigido durante a implementação

| # | Achado | Correção |
|---|---|---|
| 1 | O provedor PostgreSQL podia classificar como falha comum um erro causado pelo cancelamento da requisição | O cancelamento é verificado antes de classificar o erro |
| 2 | Falha de inicialização por configuração inválida podia chegar a quem hospeda a aplicação como `ObjectDisposedException`, sem a causa (defeito anterior à feature) | `Program.cs` registra o erro e o propaga |

## Controles verificados

- **Cifra**: AES-256-GCM, nonce aleatório por gravação, tag de 16 bytes e id da conexão como dado
  autenticado; valor alterado, copiado para outra linha ou cifrado com outra chave não é decifrado.
- **Chave**: só por `QUERYAI_ENCRYPTION_KEY`; a instância não inicia sem ela, com valor de exemplo
  ou tamanho errado; não há padrão no compose nem nas imagens.
- **Exposição**: nenhuma resposta tem campo de senha; requisições são classes sem `ToString` que a
  exponha; mensagens de validação não repetem o valor; os provedores registram só tipo e código do
  erro. Testes procuram as senhas usadas em respostas e logs, e a busca nos logs dos contêineres no
  teste de ponta a ponta não encontrou nenhuma.
- **Uso**: a senha é decifrada só no teste da conexão salva, contra o destino salvo; qualquer edição
  exige a senha de novo.
- **Injeção na string de conexão**: valores passam pelos construtores dos drivers; o endereço aceita
  apenas letras, dígitos, `.`, `-`, `_` e `:`, o que impede sockets Unix, listas de hosts e
  parâmetros extras.
- **Sem consultas**: o PostgreSQL de teste, registrando todas as instruções, não recebeu nenhuma das
  conexões de teste da aplicação. No SQL Server isso não foi medido no servidor; o provedor apenas
  abre e fecha a conexão.
- **Acesso**: os 7 endpoints exigem a conta (varredura automatizada) e os que alteram estado exigem
  o header contra CSRF.
- **Auditoria**: criação, edição e remoção registradas com id e nome da conexão.
- **Dependências**: `dotnet list package --vulnerable --include-transitive` sem achados em
  2026-11-30. Nenhuma dependência web foi adicionada.

## Riscos aceitos e pendências

| Risco | Situação |
|---|---|
| Certificado do servidor externo não é verificado: um interceptador ativo obtém a senha | Aceito na spec; documentado na instalação |
| Conectar ao banco interno é permitido | Aceito na spec; documentado na instalação |
| As chaves do Data Protection continuam sem proteção no banco interno. A revisão da feature 001 previa protegê-las quando `QUERYAI_ENCRYPTION_KEY` existisse | **Pendente**: não entrou na spec nem nas tarefas desta feature. Relevante antes de executar consultas em conexões que apontem para o banco interno |
| Usuário de banco com permissão de escrita não é detectado | A feature de consultas deve garantir credencial somente leitura (Princípio I) |
| Redefinir a conta mantém as conexões, e a conta nova pode usá-las | Hoje permite só testar; reavaliar na feature de consultas |
| O teste permite à conta autenticada sondar endereços da rede da instância | Inerente à funcionalidade; só há uma conta. Não há limite de requisições no teste |
| A senha existe em memória como `string`, e o SqlClient guarda a string de conexão em cache interno do processo | Baixo; avaliar `SqlCredential` em uma próxima etapa |
