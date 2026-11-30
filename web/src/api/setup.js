import { http } from './httpClient.js';

export const getSetupStatus = (signal) => http.get('/api/setup/status', { signal });

export const createAccount = ({ name, email, password, passwordConfirmation }) =>
  http.post('/api/setup/account', { name, email, password, passwordConfirmation });
