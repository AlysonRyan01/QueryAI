import { useState } from 'react';
import { useLocation, useNavigate, useParams } from 'react-router';
import { useQueryClient } from '@tanstack/react-query';
import { CONVERSATIONS_QUERY_KEY } from '../../api/conversations.js';
import ChatThread from './ChatThread.jsx';
import ConversationList from './ConversationList.jsx';
import styles from './ChatPage.module.css';

export default function ChatPage() {
  const { id = null } = useParams();
  const location = useLocation();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [thread, setThread] = useState({ key: location.key, locationKey: location.key });

  if (location.key !== thread.locationKey) {
    const sameThread = location.state?.thread === thread.key;
    setThread({ key: sameThread ? thread.key : location.key, locationKey: location.key });
  }

  const refreshList = () =>
    queryClient.invalidateQueries({ queryKey: CONVERSATIONS_QUERY_KEY, exact: true });

  const adopt = (conversationId) => {
    navigate(`/chat/${conversationId}`, { replace: true, state: { thread: thread.key } });
    refreshList();
  };

  const startNew = () => navigate('/chat');

  return (
    <div className={styles.page} data-layout="fill">
      <h1 className="visually-hidden">Chat</h1>
      <ConversationList
        currentId={id}
        onNew={startNew}
        onDeleted={(deleted) => deleted === id && startNew()}
      />
      <ChatThread key={thread.key} conversationId={id} onStarted={adopt} onFinished={refreshList} />
    </div>
  );
}
