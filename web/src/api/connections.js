import { http } from './httpClient.js';

export const CONNECTIONS_QUERY_KEY = ['connections'];

export const listConnections = (signal) => http.get('/api/connections', { signal });

export const getConnection = (id, signal) => http.get(`/api/connections/${id}`, { signal });

export const createConnection = (connection) => http.post('/api/connections', connection);

export const updateConnection = (id, connection) => http.put(`/api/connections/${id}`, connection);

export const removeConnection = (id) => http.delete(`/api/connections/${id}`);

export const testConnectionDraft = (access) => http.post('/api/connections/test', access);

export const testSavedConnection = (id) => http.post(`/api/connections/${id}/test`);
