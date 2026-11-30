import { Link } from 'react-router';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import QuestionAnswer from './QuestionAnswer.jsx';
import QuestionForm from './QuestionForm.jsx';
import styles from './QuestionPanel.module.css';

export default function QuestionPanel({ connectionId, settings, asking, ...formProps }) {
  const cancelled = asking.error?.name === 'AbortError';

  const content = () => {
    if (settings.isPending) return null;
    if (settings.isError)
      return <p className={styles.notice}>Não foi possível carregar as opções de IA.</p>;
    if (!settings.data.configured)
      return (
        <p className={styles.notice}>
          A IA não está configurada. O operador precisa definir QUERYAI_OPENROUTER_API_KEY. A
          consulta em SQL continua disponível.
        </p>
      );
    if (settings.data.models.length === 0)
      return (
        <p className={styles.notice}>
          Nenhum modelo definido. <Link to="/configuracoes">Adicionar um modelo</Link>
        </p>
      );
    return <QuestionForm settings={settings.data} {...formProps} />;
  };

  return (
    <section className={styles.panel} aria-label="Perguntar">
      <h2 className={styles.title}>Perguntar</h2>
      {content()}
      {cancelled && (
        <p className={styles.notice} role="status">
          Pergunta cancelada.
        </p>
      )}
      <ErrorMessage error={cancelled ? null : asking.error} />
      {asking.data && <QuestionAnswer answer={asking.data.answer} connectionId={connectionId} />}
    </section>
  );
}
