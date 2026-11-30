import { http } from './httpClient.js';

export const executeStatement = (connectionId, statement, signal, questionId) =>
  http.post(`/api/connections/${connectionId}/queries`, { statement, questionId }, { signal });
