import { Link } from 'react-router';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import { answerLink, formatMoment } from './chatMessages.js';
import styles from './ChatPage.module.css';

export default function ChatStatement({ statement, connectionId }) {
  const link = answerLink(statement.code, connectionId);

  return (
    <>
      {statement.status === 'Unanswerable' ? (
        <p className={styles.text}>{statement.message}</p>
      ) : (
        <ErrorMessage message={statement.message} />
      )}
      {statement.retryAtUtc && (
        <p className={styles.muted}>
          {`Tente novamente a partir de ${formatMoment(statement.retryAtUtc)}.`}
        </p>
      )}
      {link && (
        <p className={styles.muted}>
          <Link to={link.to}>{link.label}</Link>
        </p>
      )}
    </>
  );
}
