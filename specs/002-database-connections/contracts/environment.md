# Contract: Configuração da Instância — acréscimos

Complementa [o contrato da feature 001](../../001-project-foundation/contracts/environment.md).

| Variável | Obrigatória | Padrão | Descrição |
|---|---|---|---|
| `QUERYAI_ENCRYPTION_KEY` | **sim** | — | Chave de 32 bytes em Base64 (`openssl rand -base64 32`) que criptografa as senhas das conexões |

**Regras**

- Ausente, vazia, com valor de exemplo, fora de Base64 ou com tamanho diferente de 32 bytes: a
  instância não inicia e a mensagem cita a variável.
- Sem valor padrão na imagem nem no compose (`${QUERYAI_ENCRYPTION_KEY:?...}`).
- Faça backup da chave separado do backup do banco. Perdida ou trocada, o teste das conexões
  informa "credenciais ilegíveis" até cada uma ser editada com a senha.
- Quem atualiza de uma versão anterior precisa definir a variável antes de subir a nova versão.
