const TEST_RESULTS = {
  Succeeded: { tone: 'success', text: 'Conexão realizada com sucesso.' },
  CredentialsRejected: { tone: 'danger', text: 'Usuário ou senha recusados pelo banco.' },
  Unreachable: {
    tone: 'danger',
    text: 'Não foi possível alcançar o servidor em até 15 segundos. Verifique endereço, porta e rede.',
  },
  CredentialsUnreadable: {
    tone: 'warning',
    text: 'A senha salva não pode ser lida. Edite a conexão e informe a senha.',
  },
  Failed: {
    tone: 'danger',
    text: 'Não foi possível conectar. Revise o nome do banco e a opção "Conexão criptografada".',
  },
};

export const testResultFor = (status) => TEST_RESULTS[status] ?? TEST_RESULTS.Failed;
