import { http } from './httpClient.js';

export const AI_SETTINGS_QUERY_KEY = ['ai', 'settings'];

export const AI_USAGE_QUERY_KEY = ['ai', 'usage'];

export const getAiUsage = (signal) => http.get('/api/ai/usage', { signal });

export const getAiSettings = (signal) => http.get('/api/ai', { signal });

export const searchAiCatalog = (search, signal) =>
  http.get(`/api/ai/catalog?search=${encodeURIComponent(search)}`, { signal });

export const addAiModel = (modelId) => http.post('/api/ai/models', { modelId });

export const removeAiModel = (id) => http.delete(`/api/ai/models/${id}`);

export const setDefaultAiModel = (id) => http.put(`/api/ai/models/${id}/default`);
