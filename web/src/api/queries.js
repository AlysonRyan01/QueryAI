import { http } from './httpClient.js';

export const executeStatement = (connectionId, statement, signal) =>
  http.post(`/api/connections/${connectionId}/queries`, { statement }, { signal });
