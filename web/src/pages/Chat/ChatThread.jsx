import { useState } from 'react';
import { useSearchParams } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { AI_SETTINGS_QUERY_KEY, getAiSettings } from '../../api/ai.js';
import { CONNECTIONS_QUERY_KEY, listConnections } from '../../api/connections.js';
import {
  CHAT_SETTINGS_QUERY_KEY,
  CONVERSATIONS_QUERY_KEY,
  getChatSettings,
  getConversation,
} from '../../api/conversations.js';
import Select from '../../components/Select.jsx';
import Spinner from '../../components/Spinner.jsx';
import { consumptionText } from '../Settings/aiFormat.js';
import ChatComposer from './ChatComposer.jsx';
import ChatExchange from './ChatExchange.jsx';
import ChatNotices from './ChatNotices.jsx';
import { conversationTotal } from './conversationTotal.js';
import ExplanationToggle from './ExplanationToggle.jsx';
import Missing from './Missing.jsx';
import SavedExchange from './SavedExchange.jsx';
import useChat from './useChat.js';
import composerStyles from './ChatComposer.module.css';
import styles from './ChatPage.module.css';

export default function ChatThread({ conversationId, onStarted, onFinished }) {
  const [savedId] = useState(conversationId);
  const [search] = useSearchParams();
  const [chosen, setChosen] = useState(search.get('conexao'));
  const ai = useQuery({
    queryKey: AI_SETTINGS_QUERY_KEY,
    queryFn: ({ signal }) => getAiSettings(signal),
  });
  const connections = useQuery({
    queryKey: CONNECTIONS_QUERY_KEY,
    queryFn: ({ signal }) => listConnections(signal),
  });
  const chatSettings = useQuery({
    queryKey: CHAT_SETTINGS_QUERY_KEY,
    queryFn: ({ signal }) => getChatSettings(signal),
  });
  const saved = useQuery({
    queryKey: [...CONVERSATIONS_QUERY_KEY, savedId],
    queryFn: ({ signal }) => getConversation(savedId, signal),
    enabled: Boolean(savedId),
    staleTime: Infinity,
    gcTime: 0,
    retry: false,
  });
  const chat = useChat({ savedId, onStarted, onFinished });

  if (saved.error?.code === 'conversation_not_found') {
    return (
      <Missing title="Conversa não encontrada" link={{ to: '/chat', label: 'Voltar ao chat' }} />
    );
  }
  const loadError = saved.error ?? ai.error ?? connections.error;
  if (loadError) {
    return <Missing title="Não foi possível abrir o chat" description={loadError.title} />;
  }
  if (ai.isPending || connections.isPending || (savedId && saved.isPending)) return <Spinner />;

  const conversation = saved.data;
  const available = connections.data.filter((c) => c.kind === 'PostgreSql');
  const selected = available.find((c) => c.id === chosen) ?? available[0];
  const connection = conversation
    ? { id: conversation.connectionId, name: conversation.connectionName }
    : selected;
  const explanationEnabled = chatSettings.data?.explanationEnabled ?? true;
  const fixed = Boolean(conversation) || chat.exchanges.length > 0;

  const unavailable = () => {
    if (conversation && !conversation.connectionExists)
      return (
        <p className={styles.muted}>
          A conexão desta conversa foi removida. Você pode ler e apagar a conversa.
        </p>
      );
    if (!ai.data.configured)
      return (
        <Missing
          title="A IA não está configurada"
          description="O operador precisa definir QUERYAI_OPENROUTER_API_KEY."
        />
      );
    if (ai.data.models.length === 0)
      return (
        <Missing
          title="Nenhum modelo definido"
          link={{ to: '/configuracoes', label: 'Adicionar um modelo' }}
        />
      );
    if (!connection)
      return (
        <Missing
          title="Cadastre uma conexão PostgreSQL para conversar"
          link={{ to: '/conexoes/nova', label: 'Nova conexão' }}
        />
      );
    return null;
  };
  const reason = unavailable();
  const total = conversationTotal(conversation, chat.exchanges);

  const welcome = !conversation && chat.exchanges.length === 0 && !reason;
  const consumedAny = total.inputTokens + total.outputTokens > 0;
  const savedExchanges = conversation?.exchanges ?? [];

  return (
    <div className={`${styles.thread} ${welcome ? styles.welcome : ''}`}>
      {((fixed && connection) || consumedAny) && (
        <div className={styles.bar}>
          {fixed && connection && <p className={styles.muted}>{`Conexão: ${connection.name}`}</p>}
          {consumedAny && (
            <p className={styles.muted}>{`Total da conversa: ${consumptionText(total)}`}</p>
          )}
        </div>
      )}
      <div className={styles.scroll}>
        <div className={styles.column}>
          {welcome ? (
            <h2 className={styles.greeting}>O que você quer saber sobre os seus dados?</h2>
          ) : (
            <ol className={styles.exchanges}>
              {savedExchanges.map((exchange, index) => (
                <SavedExchange
                  key={exchange.id}
                  exchange={exchange}
                  connectionId={conversation.connectionId}
                  connectionExists={conversation.connectionExists}
                  latest={index === savedExchanges.length - 1}
                />
              ))}
              {chat.exchanges.map((exchange, index) => (
                <ChatExchange
                  key={exchange.key}
                  exchange={exchange}
                  running={chat.busy && index === chat.exchanges.length - 1}
                />
              ))}
            </ol>
          )}
        </div>
      </div>
      <div className={styles.dock}>
        <div className={styles.column}>
          {reason ?? (
            <>
              <ChatComposer
                models={ai.data.models}
                busy={chat.busy}
                onSend={(input) => chat.send({ ...input, connectionId: connection.id })}
                onCancel={chat.cancel}
              >
                {!fixed && (
                  <Select
                    label="Conexão"
                    className={composerStyles.pill}
                    options={available.map((c) => ({ value: c.id, label: c.name }))}
                    value={connection.id}
                    onChange={(event) => setChosen(event.target.value)}
                  />
                )}
                <ExplanationToggle enabled={explanationEnabled} loading={chatSettings.isPending} />
              </ChatComposer>
              <ChatNotices
                explanationEnabled={explanationEnabled}
                dataCollectionAllowed={ai.data.dataCollectionAllowed}
              />
            </>
          )}
        </div>
      </div>
    </div>
  );
}
