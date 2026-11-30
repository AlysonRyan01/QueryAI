import { useDeferredValue, useEffect, useRef, useState } from 'react';
import { Link, useParams } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Table2 } from 'lucide-react';
import { CONNECTIONS_QUERY_KEY, getConnection } from '../../api/connections.js';
import {
  getStructure,
  refreshStructure,
  setColumnExclusion,
  setObjectExclusion,
  structureQueryKey,
} from '../../api/structure.js';
import Button from '../../components/Button.jsx';
import EmptyState from '../../components/EmptyState.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import Input from '../../components/Input.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import Spinner from '../../components/Spinner.jsx';
import ViewWarning from '../../components/ViewWarning.jsx';
import ConnectionGone from '../Connections/ConnectionGone.jsx';
import { applyExclusion } from './applyExclusion.js';
import { filterStructure } from './filterStructure.js';
import { groupBySchema } from './groupBySchema.js';
import { refreshFailureFor } from './refreshMessages.js';
import RefreshSummary from './RefreshSummary.jsx';
import StructureObjectItem from './StructureObjectItem.jsx';
import styles from './StructurePage.module.css';

const formatDate = (value) =>
  new Date(value).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'short' });

const STALE_ITEM_CODES = new Set(['structure_item_not_found', 'structure_changed']);

function StructureList({ objects, saving, onExclude }) {
  const [search, setSearch] = useState('');
  const term = useDeferredValue(search);
  const visible = filterStructure(objects, term);
  const groups = groupBySchema(visible.map((entry) => ({ ...entry, schema: entry.object.schema })));

  return (
    <>
      <Input
        label="Buscar"
        type="search"
        placeholder="Schema, tabela, visão ou coluna"
        autoComplete="off"
        value={search}
        onChange={(event) => setSearch(event.target.value)}
        className={styles.search}
      />
      {visible.length === 0 && <p className={styles.noResults}>Nenhum item encontrado.</p>}
      {groups.map(([schema, entries]) => (
        <section key={schema} className={styles.schema}>
          <h2>{schema}</h2>
          <ul className={styles.objects}>
            {entries.map(({ object, columns, expand }) => (
              <StructureObjectItem
                key={`${object.id}-${expand}`}
                object={object}
                columns={columns}
                expand={expand}
                saving={saving}
                onExclude={onExclude}
              />
            ))}
          </ul>
        </section>
      ))}
    </>
  );
}

function StructureView({ connectionId }) {
  const queryClient = useQueryClient();
  const queryKey = structureQueryKey(connectionId);
  const connection = useQuery({
    queryKey: [...CONNECTIONS_QUERY_KEY, connectionId],
    queryFn: ({ signal }) => getConnection(connectionId, signal),
  });
  const structure = useQuery({
    queryKey,
    queryFn: ({ signal }) => getStructure(connectionId, signal),
  });
  const refresh = useMutation({
    mutationFn: () => refreshStructure(connectionId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
    onError: async (error) => {
      if (STALE_ITEM_CODES.has(error.code)) await queryClient.invalidateQueries({ queryKey });
    },
  });

  const exclude = useMutation({
    mutationFn: ({ type, id, isExcluded }) =>
      (type === 'object' ? setObjectExclusion : setColumnExclusion)(connectionId, id, isExcluded),
    onSuccess: (_, change) =>
      queryClient.setQueryData(queryKey, (current) => applyExclusion(current, change)),
    onError: async (error) => {
      if (STALE_ITEM_CODES.has(error.code)) await queryClient.invalidateQueries({ queryKey });
    },
  });

  const neverRead = structure.data?.readAtUtc === null;
  const firstReadStarted = useRef(false);
  const { mutate: startRead } = refresh;

  useEffect(() => {
    if (!neverRead || firstReadStarted.current) return;
    firstReadStarted.current = true;
    startRead();
  }, [neverRead, startRead]);

  const loadError = structure.error ?? refresh.error;
  const goneError = [loadError, exclude.error].find((e) => e?.code === 'connection_not_found');
  if (goneError) return <ConnectionGone error={goneError} />;

  const data = structure.data;
  const failure = refreshFailureFor(refresh.data?.status);
  const summary = refresh.variables?.requested ? refresh.data?.summary : null;

  const requestUpdate = () => {
    exclude.reset();
    refresh.mutate({ requested: true });
  };

  return (
    <>
      <PageHeader
        title="Estrutura"
        description={connection.data ? `Conexão ${connection.data.name}` : null}
        actions={
          data?.readAtUtc ? (
            <Button variant="secondary" loading={refresh.isPending} onClick={requestUpdate}>
              Atualizar
            </Button>
          ) : null
        }
      />
      <p className={styles.back}>
        <Link to="/conexoes">Voltar para as conexões</Link>
      </p>
      {(structure.isPending || refresh.isPending) && <Spinner size={28} />}
      <ErrorMessage error={loadError} />
      <ErrorMessage error={exclude.error} />
      <ErrorMessage message={failure} />
      {neverRead && !refresh.isPending && (failure || refresh.error) && (
        <Button variant="secondary" onClick={() => refresh.mutate()}>
          Tentar novamente
        </Button>
      )}
      {data?.readAtUtc && (
        <>
          <p className={styles.readAt}>Lida em {formatDate(data.readAtUtc)}</p>
          {data.outdated && (
            <p className={styles.outdated}>
              A estrutura está desatualizada porque a conexão mudou. Clique em Atualizar.
            </p>
          )}
          {summary && <RefreshSummary summary={summary} />}
          <ViewWarning objects={data.objects} />
          {data.objects.length === 0 && (
            <EmptyState
              icon={Table2}
              title="Nenhuma tabela ou visão legível"
              description="Confira as permissões do usuário da conexão no banco."
            />
          )}
          {data.objects.length > 0 && (
            <StructureList
              objects={data.objects}
              saving={exclude.isPending}
              onExclude={exclude.mutate}
            />
          )}
        </>
      )}
    </>
  );
}

export default function StructurePage() {
  const { id } = useParams();
  return <StructureView key={id} connectionId={id} />;
}
