import ErrorMessage from '../../components/ErrorMessage.jsx';
import { consumptionText } from '../Settings/aiFormat.js';
import ChatExplanation from './ChatExplanation.jsx';
import ChatResult from './ChatResult.jsx';
import ChatStatement from './ChatStatement.jsx';
import ThinkingIndicator from './ThinkingIndicator.jsx';
import useScrollToStart from './useScrollToStart.js';
import styles from './ChatPage.module.css';

export default function ChatExchange({ exchange, running }) {
  const { question, connectionId, statement, result, explanation, done, failed } = exchange;
  const consumed = done && done.inputTokens + done.outputTokens > 0;
  const item = useScrollToStart(true, running);

  return (
    <li ref={item} className={styles.exchange}>
      <p className={styles.question}>{question}</p>
      <div className={styles.answer}>
        {running && <ThinkingIndicator />}
        {statement && statement.status !== 'Answered' && (
          <ChatStatement statement={statement} connectionId={connectionId} />
        )}
        {explanation && <ChatExplanation explanation={explanation} />}
        {result && <ChatResult result={result} connectionId={connectionId} />}
        {statement?.sql && (
          <details className={styles.sql}>
            <summary>SQL</summary>
            <pre>{statement.sql}</pre>
          </details>
        )}
        {consumed && (
          <p className={styles.muted}>{`Modelo ${statement?.model} · ${consumptionText(done)}`}</p>
        )}
        {exchange.cancelled && (
          <p className={styles.muted} role="status">
            Resposta cancelada.
          </p>
        )}
        <ErrorMessage message={failed?.message} />
        <ErrorMessage error={exchange.error} />
      </div>
    </li>
  );
}
