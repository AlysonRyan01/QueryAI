import styles from './ChatPage.module.css';

export default function ThinkingIndicator() {
  return (
    <p className={styles.thinking} role="status">
      <span className={styles.dots} aria-hidden="true">
        <span />
        <span />
        <span />
      </span>
      Pensando...
    </p>
  );
}
