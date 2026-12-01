import { useState } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { Trash2 } from 'lucide-react';
import { CONVERSATIONS_QUERY_KEY, listConversations } from '../../api/conversations.js';
import Button from '../../components/Button.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import Spinner from '../../components/Spinner.jsx';
import DeleteConversationModal from './DeleteConversationModal.jsx';
import styles from './ConversationList.module.css';

const formatDay = (value) => new Date(value).toLocaleDateString('pt-BR');

export default function ConversationList({ currentId, onNew, onDeleted }) {
  const [open, setOpen] = useState(false);
  const [removing, setRemoving] = useState(null);
  const { data, error, isPending } = useQuery({
    queryKey: CONVERSATIONS_QUERY_KEY,
    queryFn: ({ signal }) => listConversations(signal),
  });

  return (
    <aside className={styles.sidebar}>
      <div className={styles.controls}>
        <Button variant="secondary" size="sm" className={styles.create} onClick={onNew}>
          Nova conversa
        </Button>
        <Button
          variant="secondary"
          size="sm"
          className={styles.toggle}
          aria-expanded={open}
          onClick={() => setOpen((value) => !value)}
        >
          {open ? 'Ocultar conversas' : 'Ver conversas'}
        </Button>
      </div>
      <nav aria-label="Conversas" className={`${styles.list} ${open ? styles.open : ''}`}>
        {isPending && <Spinner />}
        <ErrorMessage error={error} />
        {data?.length === 0 && <p className={styles.empty}>Nenhuma conversa ainda.</p>}
        <ul>
          {data?.map((conversation) => (
            <li key={conversation.id} className={styles.item}>
              <Link
                to={`/chat/${conversation.id}`}
                className={styles.link}
                aria-current={conversation.id === currentId ? 'page' : undefined}
                onClick={() => setOpen(false)}
              >
                <span className={styles.title}>{conversation.title}</span>
                <small>{`${conversation.connectionName} · ${formatDay(conversation.updatedAtUtc)}`}</small>
              </Link>
              <button
                type="button"
                className={styles.remove}
                aria-label={`Apagar ${conversation.title}`}
                title="Apagar"
                onClick={() => setRemoving(conversation)}
              >
                <Trash2 size={15} aria-hidden="true" />
              </button>
            </li>
          ))}
        </ul>
      </nav>
      {removing && (
        <DeleteConversationModal
          conversation={removing}
          onClose={() => setRemoving(null)}
          onDeleted={onDeleted}
        />
      )}
    </aside>
  );
}
