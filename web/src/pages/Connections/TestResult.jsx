import { testResultFor } from './testMessages.js';
import styles from './TestResult.module.css';

export default function TestResult({ status }) {
  const result = status ? testResultFor(status) : null;

  return (
    <div role="status">
      {result && <p className={`${styles.result} ${styles[result.tone]}`}>{result.text}</p>}
    </div>
  );
}
