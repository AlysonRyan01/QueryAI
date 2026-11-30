import { useId, useState } from 'react';
import { ChevronDown, ChevronRight } from 'lucide-react';
import Badge from '../../components/Badge.jsx';
import styles from './StructurePage.module.css';

function BlockBox({ label, checked, disabled, onChange }) {
  return (
    <label className={styles.block}>
      <input
        type="checkbox"
        aria-label={label}
        checked={checked}
        disabled={disabled}
        onChange={(event) => onChange(event.target.checked)}
      />
      Bloquear
    </label>
  );
}

export default function StructureObjectItem({ object, columns, expand, saving, onExclude }) {
  const [chosen, setChosen] = useState(null);
  const open = chosen ?? expand;
  const columnsId = useId();
  const Chevron = open ? ChevronDown : ChevronRight;
  const fullName = `${object.schema}.${object.name}`;

  return (
    <li className={styles.object}>
      <div className={styles.header}>
        <button
          type="button"
          className={styles.toggle}
          aria-expanded={open}
          aria-controls={open ? columnsId : undefined}
          onClick={() => setChosen(!open)}
        >
          <Chevron size={16} aria-hidden="true" />
          <span className={styles.label}>
            <span className={styles.name}>{object.name}</span>
            <Badge>{object.kind === 'View' ? 'Visão' : 'Tabela'}</Badge>
            {object.isExcluded && <Badge tone="warning">Não consultável</Badge>}
          </span>
        </button>
        <BlockBox
          label={`Bloquear ${fullName}`}
          checked={object.isExcluded}
          disabled={saving}
          onChange={(isExcluded) => onExclude({ type: 'object', id: object.id, isExcluded })}
        />
      </div>
      {open && (
        <ul id={columnsId} className={styles.columns}>
          {columns.map((column) => (
            <li key={column.id} className={styles.column}>
              <span className={styles.label}>
                <span className={styles.name}>{column.name}</span>
                {(object.isExcluded || column.isExcluded) && (
                  <Badge tone="warning">Não consultável</Badge>
                )}
              </span>
              <span className={styles.type}>{column.dataType}</span>
              <BlockBox
                label={`Bloquear ${fullName}.${column.name}`}
                checked={column.isExcluded}
                disabled={saving || object.isExcluded}
                onChange={(isExcluded) => onExclude({ type: 'column', id: column.id, isExcluded })}
              />
            </li>
          ))}
        </ul>
      )}
    </li>
  );
}
