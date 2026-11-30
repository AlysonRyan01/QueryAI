import { useId } from 'react';
import styles from './Checkbox.module.css';

export default function Checkbox({ label, hint, id, className = '', ...rest }) {
  const generatedId = useId();
  const checkboxId = id ?? generatedId;

  return (
    <div className={`${styles.field} ${className}`}>
      <div className={styles.row}>
        <input
          id={checkboxId}
          type="checkbox"
          className={styles.checkbox}
          aria-describedby={hint ? `${checkboxId}-hint` : undefined}
          {...rest}
        />
        <label htmlFor={checkboxId} className={styles.label}>
          {label}
        </label>
      </div>
      {hint && (
        <span id={`${checkboxId}-hint`} className={styles.hint}>
          {hint}
        </span>
      )}
    </div>
  );
}
