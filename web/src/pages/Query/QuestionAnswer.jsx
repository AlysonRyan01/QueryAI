import { Link } from 'react-router';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import { consumptionText } from '../Settings/aiFormat.js';
import { answerLink } from './questionMessages.js';
import styles from './QuestionPanel.module.css';

const formatMoment = (value) =>
  new Date(value).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'medium' });

export default function QuestionAnswer({ answer, connectionId }) {
  const link = answerLink(answer.code, connectionId);
  const consumed = answer.inputTokens + answer.outputTokens > 0;

  return (
    <div className={styles.answer}>
      {answer.explanation && <p className={styles.explanation}>{answer.explanation}</p>}
      <ErrorMessage message={answer.message} />
      {answer.retryAtUtc && (
        <p>{`Tente novamente a partir de ${formatMoment(answer.retryAtUtc)}.`}</p>
      )}
      {link && (
        <p>
          <Link to={link.to}>{link.label}</Link>
        </p>
      )}
      {consumed && (
        <p className={styles.consumption}>
          {`Modelo ${answer.model} · ${consumptionText(answer)}`}
        </p>
      )}
    </div>
  );
}
