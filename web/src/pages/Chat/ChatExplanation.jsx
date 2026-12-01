import styles from './ChatPage.module.css';

export default function ChatExplanation({ explanation }) {
  if (explanation.status !== 'Generated') {
    return explanation.message ? <p className={styles.muted}>{explanation.message}</p> : null;
  }

  return (
    <div className={styles.explanation}>
      <p className={styles.label}>Explicação gerada por IA</p>
      <p className={styles.text}>{explanation.text}</p>
      {explanation.partial && <p className={styles.muted}>{explanation.message}</p>}
    </div>
  );
}
