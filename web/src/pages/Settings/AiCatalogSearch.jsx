import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { addAiModel, AI_SETTINGS_QUERY_KEY, searchAiCatalog } from '../../api/ai.js';
import Badge from '../../components/Badge.jsx';
import Button from '../../components/Button.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import Input from '../../components/Input.jsx';
import Spinner from '../../components/Spinner.jsx';
import { priceText } from './aiFormat.js';
import styles from './AiSettings.module.css';

export default function AiCatalogSearch({ listed }) {
  const queryClient = useQueryClient();
  const [text, setText] = useState('');
  const [search, setSearch] = useState(null);
  const catalog = useQuery({
    queryKey: ['ai', 'catalog', search],
    queryFn: ({ signal }) => searchAiCatalog(search, signal),
    enabled: search !== null,
    retry: false,
  });
  const add = useMutation({
    mutationFn: addAiModel,
    onSettled: () => queryClient.invalidateQueries({ queryKey: AI_SETTINGS_QUERY_KEY }),
  });
  const listedIds = new Set(listed.map((model) => model.modelId));

  const submit = (event) => {
    event.preventDefault();
    add.reset();
    setSearch(text.trim());
  };

  return (
    <>
      <form className={styles.search} onSubmit={submit}>
        <Input
          label="Buscar modelo"
          maxLength={100}
          placeholder="Nome ou identificador"
          className={styles.searchField}
          value={text}
          onChange={(event) => setText(event.target.value)}
        />
        <Button type="submit" variant="secondary">
          Buscar
        </Button>
      </form>
      {catalog.isFetching && <Spinner />}
      <ErrorMessage error={catalog.error ?? add.error} />
      {catalog.data?.length === 0 && <p className={styles.muted}>Nenhum modelo encontrado.</p>}
      {catalog.data?.length > 0 && (
        <ul className={`${styles.list} ${styles.results}`}>
          {catalog.data.map((model) => (
            <li key={model.modelId} className={styles.item}>
              <div className={styles.identity}>
                <strong>{model.name}</strong>
                <span className={styles.muted}>{model.modelId}</span>
                <span className={styles.muted}>{priceText(model)}</span>
                {!model.structuredOutput && (
                  <div className={styles.badges}>
                    <Badge>sem formato garantido</Badge>
                  </div>
                )}
              </div>
              <div className={styles.actions}>
                <Button
                  variant="secondary"
                  size="sm"
                  disabled={listedIds.has(model.modelId) || add.isPending}
                  aria-label={`Adicionar ${model.name}`}
                  onClick={() => add.mutate(model.modelId)}
                >
                  {listedIds.has(model.modelId) ? 'Na lista' : 'Adicionar'}
                </Button>
              </div>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
