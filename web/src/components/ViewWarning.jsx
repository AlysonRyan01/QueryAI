import styles from './ViewWarning.module.css';

const hasBlockedItem = (object) =>
  object.isExcluded || object.columns.some((column) => column.isExcluded);

export default function ViewWarning({ objects }) {
  const views = objects.filter((object) => object.kind === 'View' && !object.isExcluded);
  if (views.length === 0 || !objects.some(hasBlockedItem)) return null;

  return (
    <div className={styles.warning}>
      <p>Visões liberadas podem expor itens bloqueados:</p>
      <ul>
        {views.map((view) => (
          <li key={view.id}>{`${view.schema}.${view.name}`}</li>
        ))}
      </ul>
    </div>
  );
}
