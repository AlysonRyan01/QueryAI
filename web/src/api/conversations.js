import { postEvents } from './eventStream.js';
import { http } from './httpClient.js';

export const CHAT_SETTINGS_QUERY_KEY = ['chat', 'settings'];

export const CONVERSATIONS_QUERY_KEY = ['conversations'];

export const listConversations = (signal) => http.get('/api/conversations', { signal });

export const getConversation = (id, signal) => http.get(`/api/conversations/${id}`, { signal });

export const deleteConversation = (id) => http.delete(`/api/conversations/${id}`);

export const getChatSettings = (signal) => http.get('/api/chat/settings', { signal });

export const saveChatSettings = (settings) => http.put('/api/chat/settings', settings);

export const sendChatMessage = ({ conversationId, connectionId, question, modelId }, options) =>
  conversationId
    ? postEvents(`/api/conversations/${conversationId}/messages`, { question, modelId }, options)
    : postEvents('/api/conversations', { connectionId, question, modelId }, options);
