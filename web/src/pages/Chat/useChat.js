import { useEffect, useRef, useState } from 'react';
import { sendChatMessage } from '../../api/conversations.js';

export default function useChat({ savedId, onStarted, onFinished }) {
  const [conversationId, setConversationId] = useState(savedId);
  const [exchanges, setExchanges] = useState([]);
  const [busy, setBusy] = useState(false);
  const running = useRef(null);
  const nextKey = useRef(0);

  useEffect(() => () => running.current?.abort(), []);

  const send = async ({ connectionId, question, modelId }) => {
    const controller = new AbortController();
    running.current = controller;
    nextKey.current += 1;
    const key = `live-${nextKey.current}`;
    const update = (change) =>
      setExchanges((list) =>
        list.map((item) => (item.key === key ? { ...item, ...change } : item)),
      );

    setExchanges((list) => [...list, { key, question, connectionId }]);
    setBusy(true);
    const received = {};
    try {
      await sendChatMessage(
        { conversationId, connectionId, question, modelId },
        {
          signal: controller.signal,
          onEvent: (name, data) => {
            received[name] = data;
            if (name === 'started' && !conversationId) {
              setConversationId(data.conversationId);
              onStarted?.(data.conversationId);
            }
          },
        },
      );
      update(received);
    } catch (error) {
      update(error.name === 'AbortError' ? { cancelled: true } : { ...received, error });
    } finally {
      setBusy(false);
      onFinished?.();
    }
  };

  const cancel = () => running.current?.abort();

  return { conversationId, exchanges, busy, send, cancel };
}
