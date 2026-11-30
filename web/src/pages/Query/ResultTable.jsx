import styles from './QueryPage.module.css';

const formatCount = (count) => `${count} ${count === 1 ? 'linha' : 'linhas'}`;

export default function ResultTable({ result }) {
  const { columns, rows, truncated, durationMs } = result;

  return (
    <section className={styles.result} aria-label="Resultado">
      <p className={styles.meta} role="status">
        {`${formatCount(rows.length)} em ${durationMs} ms`}
      </p>
      {truncated && (
        <p className={styles.truncated}>
          O resultado foi cortado: são mostradas apenas as primeiras linhas.
        </p>
      )}
      <div className={styles.scroll}>
        <table className={styles.table}>
          <thead>
            <tr>
              {columns.map((column, index) => (
                <th key={index} scope="col">
                  <div className={styles.cell}>{column}</div>
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {rows.map((row, rowIndex) => (
              <tr key={rowIndex}>
                {row.map((cell, index) => (
                  <td key={index}>
                    <div className={styles.cell}>
                      {cell === null ? <span className={styles.null}>NULL</span> : cell}
                    </div>
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {rows.length === 0 && <p className={styles.meta}>Nenhuma linha encontrada.</p>}
    </section>
  );
}
