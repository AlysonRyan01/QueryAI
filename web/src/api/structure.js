import { http } from './httpClient.js';
import { CONNECTIONS_QUERY_KEY } from './connections.js';

export const structureQueryKey = (connectionId) => [
  ...CONNECTIONS_QUERY_KEY,
  connectionId,
  'structure',
];

const structureUrl = (connectionId) => `/api/connections/${connectionId}/structure`;

export const setObjectExclusion = (connectionId, objectId, isExcluded) =>
  http.put(`${structureUrl(connectionId)}/objects/${objectId}`, { isExcluded });

export const setColumnExclusion = (connectionId, columnId, isExcluded) =>
  http.put(`${structureUrl(connectionId)}/columns/${columnId}`, { isExcluded });

export const getStructure = (connectionId, signal) =>
  http.get(structureUrl(connectionId), { signal });

export const refreshStructure = (connectionId) =>
  http.post(`${structureUrl(connectionId)}/refresh`);
