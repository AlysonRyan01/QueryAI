import ErrorMessage from '../../components/ErrorMessage.jsx';
import { consumptionText } from '../Settings/aiFormat.js';
import ChatExplanation from './ChatExplanation.jsx';
import ReopenedResult from './ReopenedResult.jsx';
import { savedExplanation } from './savedExplanation.js';
import useScrollToStart from './useScrollToStart.js';
import styles from './ChatPage.module.css';

const PLAIN_STATUSES = new Set(['Unanswerable', 'OffTopic', 'Cancelled']);

export default function SavedExchange({ exchange, connectionId, connectionExists, latest }) {
  const { question, status, message, sql, questionId, model } = exchange;
  const completed = status === 'Completed';
  const explanation = completed ? savedExplanation(exchange) : null;
  const consumed = exchange.inputTokens + exchange.outputTokens > 0;
  const item = useScrollToStart(latest);

  return (
    <li ref={item} className={styles.exchange}>
      <p className={styles.question}>{question}</p>
      <div className={styles.answer}>
        {status === 'Pending' && <p className={styles.muted}>Resposta interrompida.</p>}
        {!completed && PLAIN_STATUSES.has(status) && <p className={styles.text}>{message}</p>}
        {!completed && !PLAIN_STATUSES.has(status) && <ErrorMessage message={message} />}
        {explanation && <ChatExplanation explanation={explanation} />}
        {completed && connectionExists && (
          <ReopenedResult connectionId={connectionId} sql={sql} questionId={questionId} />
        )}
        {sql && (
          <details className={styles.sql}>
            <summary>SQL</summary>
            <pre>{sql}</pre>
          </details>
        )}
        {consumed && (
          <p className={styles.muted}>{`Modelo ${model} · ${consumptionText(exchange)}`}</p>
        )}
      </div>
    </li>
  );
}
