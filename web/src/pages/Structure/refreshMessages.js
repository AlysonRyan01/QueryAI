const REFRESH_FAILURES = {
  CredentialsRejected: 'Usuário ou senha recusados pelo banco.',
  Unreachable: 'Não foi possível alcançar o servidor. Verifique endereço, porta e rede.',
  CredentialsUnreadable: 'A senha salva não pode ser lida. Edite a conexão e informe a senha.',
  TimedOut: 'A leitura passou de 60 segundos e foi interrompida.',
  TooLarge: 'O banco é grande demais para ser lido: mais de 200.000 colunas.',
  Failed: 'Não foi possível ler a estrutura. Revise os dados da conexão.',
};

export const refreshFailureFor = (status) =>
  status && status !== 'Succeeded' ? (REFRESH_FAILURES[status] ?? REFRESH_FAILURES.Failed) : null;
