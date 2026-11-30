const STATUS_MESSAGES = {
  CredentialsRejected: 'Usuário ou senha recusados pelo banco.',
  Unreachable: 'Não foi possível alcançar o servidor. Verifique endereço, porta e rede.',
  CredentialsUnreadable: 'A senha salva não pode ser lida. Edite a conexão e informe a senha.',
  TimedOut: 'A consulta passou de 30 segundos e foi interrompida.',
};

export function failureMessage(result) {
  if (!result || result.status === 'Succeeded' || result.status === 'Rejected') return null;
  if (result.status !== 'Failed') return STATUS_MESSAGES[result.status] ?? null;

  return result.message
    ? `O banco não conseguiu executar a consulta: ${result.message}`
    : 'O banco não conseguiu executar a consulta.';
}
