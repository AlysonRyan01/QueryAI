import styles from './StructurePage.module.css';

export default function RefreshSummary({ summary }) {
  const discarded = summary.discardedExclusions;

  return (
    <div className={styles.summary} role="status">
      <p>Estrutura atualizada.</p>
      <p>{`Tabelas e visões: ${summary.addedObjects} adicionadas, ${summary.removedObjects} removidas.`}</p>
      <p>{`Colunas: ${summary.addedColumns} adicionadas, ${summary.removedColumns} removidas.`}</p>
      {discarded.length === 0 ? (
        <p>Nenhum bloqueio foi descartado.</p>
      ) : (
        <>
          <p>Bloqueios descartados, agora liberados se o item foi renomeado:</p>
          <ul>
            {discarded.map((item) => (
              <li key={item}>{item}</li>
            ))}
          </ul>
        </>
      )}
    </div>
  );
}
