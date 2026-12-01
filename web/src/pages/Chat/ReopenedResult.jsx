import { useEffect, useRef } from 'react';
import { useMutation } from '@tanstack/react-query';
import { executeStatement } from '../../api/queries.js';
import Button from '../../components/Button.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import ChatResult from './ChatResult.jsx';
import styles from './ChatPage.module.css';

export default function ReopenedResult({ connectionId, sql, questionId }) {
  const running = useRef(null);
  const execution = useMutation({
    mutationFn: () => {
      running.current = new AbortController();
      return executeStatement(connectionId, sql, running.current.signal, questionId);
    },
  });

  useEffect(() => () => running.current?.abort(), []);

  const cancelled = execution.error?.name === 'AbortError';

  return (
    <>
      <div className={styles.actions}>
        <Button
          variant="secondary"
          size="sm"
          loading={execution.isPending}
          onClick={() => execution.mutate()}
        >
          Mostrar resultado
        </Button>
        {execution.isPending && (
          <Button variant="secondary" size="sm" onClick={() => running.current?.abort()}>
            Cancelar
          </Button>
        )}
      </div>
      <p className={styles.muted}>Os dados podem ter mudado desde esta resposta.</p>
      <ErrorMessage error={cancelled ? null : execution.error} />
      {execution.data && <ChatResult result={execution.data} connectionId={connectionId} />}
    </>
  );
}
