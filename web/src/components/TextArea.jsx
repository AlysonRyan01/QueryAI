import { useId } from 'react';
import styles from './TextArea.module.css';

export default function TextArea({ label, error, id, className = '', rows = 3, ...rest }) {
  const generatedId = useId();
  const textAreaId = id ?? generatedId;

  return (
    <div className={`${styles.field} ${className}`}>
      <label htmlFor={textAreaId} className={styles.label}>
        {label}
      </label>
      <textarea
        id={textAreaId}
        rows={rows}
        className={`${styles.textArea} ${error ? styles.invalid : ''}`}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? `${textAreaId}-error` : undefined}
        {...rest}
      />
      {error && (
        <span id={`${textAreaId}-error`} className={styles.error} role="alert">
          {error}
        </span>
      )}
    </div>
  );
}
