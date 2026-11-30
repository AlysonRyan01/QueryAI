import { useMutation, useQueryClient } from '@tanstack/react-query';
import { AI_SETTINGS_QUERY_KEY, removeAiModel, setDefaultAiModel } from '../../api/ai.js';
import Badge from '../../components/Badge.jsx';
import Button from '../../components/Button.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import styles from './AiSettings.module.css';

export default function AiModelList({ models }) {
  const queryClient = useQueryClient();
  const refresh = () => queryClient.invalidateQueries({ queryKey: AI_SETTINGS_QUERY_KEY });
  const makeDefault = useMutation({ mutationFn: setDefaultAiModel, onSettled: refresh });
  const remove = useMutation({ mutationFn: removeAiModel, onSettled: refresh });
  const busy = makeDefault.isPending || remove.isPending;

  if (models.length === 0) return <p className={styles.muted}>Nenhum modelo na lista.</p>;

  return (
    <>
      <ErrorMessage error={makeDefault.error ?? remove.error} />
      <ul className={styles.list}>
        {models.map((model) => (
          <li key={model.id} className={styles.item}>
            <div className={styles.identity}>
              <strong>{model.name}</strong>
              <span className={styles.muted}>{model.modelId}</span>
              <div className={styles.badges}>
                {model.isDefault && <Badge>Padrão</Badge>}
                {!model.structuredOutput && <Badge>sem formato garantido</Badge>}
              </div>
            </div>
            <div className={styles.actions}>
              {!model.isDefault && (
                <Button
                  variant="secondary"
                  size="sm"
                  disabled={busy}
                  aria-label={`Tornar padrão ${model.name}`}
                  onClick={() => makeDefault.mutate(model.id)}
                >
                  Tornar padrão
                </Button>
              )}
              <Button
                variant="secondary"
                size="sm"
                disabled={busy}
                aria-label={`Remover ${model.name}`}
                onClick={() => remove.mutate(model.id)}
              >
                Remover
              </Button>
            </div>
          </li>
        ))}
      </ul>
    </>
  );
}
