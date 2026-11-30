import { findDatabaseKind } from './databaseKinds.js';

const HOST_PATTERN = /^(?!-)[A-Za-z0-9._:-]{1,253}$/;

export const EMPTY_FORM = {
  name: '',
  description: '',
  kind: 'PostgreSql',
  host: '',
  port: findDatabaseKind('PostgreSql').defaultPort,
  database: '',
  username: '',
  password: '',
  useEncryption: true,
};

export const toForm = (connection) => ({
  name: connection.name,
  description: connection.description ?? '',
  kind: connection.kind,
  host: connection.host,
  port: String(connection.port),
  database: connection.database,
  username: connection.username,
  password: '',
  useEncryption: connection.useEncryption,
});

export function validateAccess(form) {
  const errors = {};
  const port = Number(form.port);
  const database = form.database.trim();
  const username = form.username.trim();

  if (!HOST_PATTERN.test(form.host.trim())) errors.host = 'Informe um endereço válido.';
  if (!/^\d+$/.test(form.port.trim()) || port < 1 || port > 65535)
    errors.port = 'A porta deve estar entre 1 e 65535.';
  if (!database) errors.database = 'Informe o nome do banco.';
  else if (database.length > 128) errors.database = 'Use no máximo 128 caracteres.';
  if (!username) errors.username = 'Informe o usuário do banco.';
  else if (username.length > 128) errors.username = 'Use no máximo 128 caracteres.';
  if (!form.password) errors.password = 'Informe a senha.';
  else if (form.password.length > 1024) errors.password = 'Use no máximo 1024 caracteres.';

  return errors;
}

export function validateConnection(form) {
  const errors = validateAccess(form);
  const name = form.name.trim();

  if (name.length < 2 || name.length > 80) errors.name = 'O nome deve ter entre 2 e 80 caracteres.';
  if (form.description.trim().length > 500)
    errors.description = 'A descrição deve ter no máximo 500 caracteres.';

  return errors;
}

export const toAccess = (form) => ({
  kind: form.kind,
  host: form.host.trim(),
  port: Number(form.port),
  database: form.database.trim(),
  username: form.username.trim(),
  password: form.password,
  useEncryption: form.useEncryption,
});

export const toConnection = (form) => ({
  name: form.name.trim(),
  description: form.description.trim() || null,
  ...toAccess(form),
});

export function serverFieldErrors(error) {
  if (error?.code === 'connection_name_taken') return { name: error.title };

  const entries = Object.entries(error?.errors ?? {})
    .filter(([, messages]) => messages?.length)
    .map(([field, messages]) => [field, messages[0]]);
  return Object.fromEntries(entries);
}
