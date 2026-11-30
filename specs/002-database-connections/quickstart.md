# Quickstart / Validação: Conexões com Bancos de Dados

Contratos: [openapi.yaml](./contracts/openapi.yaml),
[environment.md](./contracts/environment.md), [ui-routes.md](./contracts/ui-routes.md).
Dados: [data-model.md](./data-model.md).

## Pré-requisitos

- Docker 24+ com Compose v2.
- Para desenvolvimento: .NET SDK 10 e Node.js 24.
- Um PostgreSQL e um SQL Server acessíveis pela instância, com um usuário somente leitura.

## 1. Subir

```bash
cp .env.example .env
```

Preencha `POSTGRES_PASSWORD` e `QUERYAI_ENCRYPTION_KEY` (`openssl rand -base64 32`).

```bash
docker compose up -d --build
docker compose ps
```

**Falha esperada**: sem `QUERYAI_ENCRYPTION_KEY` o compose recusa citando a variável; com
`change-me` ou `abc` o container `api` encerra e loga o nome dela.

## 2. Cadastrar e testar (US1)

Para cada tipo de banco:

1. `/conexoes` → "Nova conexão" → testar: sucesso. Salvar: aparece na lista. O fluxo leva menos de
   2 minutos (SC-001).
2. Senha errada → "usuário ou senha recusados".
3. Endereço `10.255.255.1` → servidor inalcançável em até 15 s (SC-002).
4. Salvar sem testar funciona; repetir um nome é recusado.

## 3. Editar e remover (US2)

1. Editar sem senha → o formulário e a API exigem a senha.
2. Informar nova senha, salvar e testar pela lista.
3. Remover pede confirmação. Em duas abas, remover em uma e salvar na outra → conexão inexistente.

## 4. Segredos e chave (SC-003)

```bash
docker compose logs api | grep -F "$SENHA_USADA_NOS_TESTES"
```

Nenhum resultado, e nenhuma resposta tem campo de senha. Troque `QUERYAI_ENCRYPTION_KEY`, recrie o
`api` e teste uma conexão: "senha salva não pode ser lida"; editar com a senha resolve.

## 5. Atualização (SC-005)

Suba a versão anterior, crie a conta, adicione a chave ao `.env`, atualize e confirme que o login e
os dados continuam.

## 6. Testes automatizados

```bash
dotnet test QueryAI.slnx
cd web && npm test && npm run lint && npm run build
```
