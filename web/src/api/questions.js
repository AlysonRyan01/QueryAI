import { http } from './httpClient.js';

export const askQuestion = (connectionId, { question, modelId }, signal) =>
  http.post(`/api/connections/${connectionId}/questions`, { question, modelId }, { signal });
