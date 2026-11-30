import { useState } from 'react';
import { Link } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Database } from 'lucide-react';
import {
  CONNECTIONS_QUERY_KEY,
  listConnections,
  testSavedConnection,
} from '../../api/connections.js';
import Badge from '../../components/Badge.jsx';
import Button from '../../components/Button.jsx';
import buttonStyles from '../../components/Button.module.css';
import EmptyState from '../../components/EmptyState.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import Spinner from '../../components/Spinner.jsx';
import { findDatabaseKind } from './databaseKinds.js';
import DeleteConnectionModal from './DeleteConnectionModal.jsx';
import TestResult from './TestResult.jsx';
import styles from './ConnectionsPage.module.css';

function NewConnectionLink() {
  return (
    <Link
      to="/conexoes/nova"
      className={`${buttonStyles.button} ${buttonStyles.primary} ${buttonStyles.md} ${styles.linkButton}`}
    >
      Nova conexão
    </Link>
  );
}

function ConnectionItem({ connection, onRemove, onGone }) {
  const queryClient = useQueryClient();
  const test = useMutation({
    mutationFn: () => testSavedConnection(connection.id),
    onError: async (error) => {
      if (error.status !== 404) return;
      onGone(error);
      await queryClient.invalidateQueries({ queryKey: CONNECTIONS_QUERY_KEY });
    },
  });

  return (
    <li className={styles.item}>
      <div className={styles.summary}>
        <div className={styles.identity}>
          <div className={styles.title}>
            <h2>{connection.name}</h2>
            <Badge>{findDatabaseKind(connection.kind)?.label ?? connection.kind}</Badge>
          </div>
          <p className={styles.destination}>
            {`${connection.host}:${connection.port} / ${connection.database}`}
          </p>
          {connection.description && <p className={styles.description}>{connection.description}</p>}
        </div>
        <div className={styles.actions}>
          <Button
            variant="secondary"
            size="sm"
            loading={test.isPending}
            aria-label={`Testar ${connection.name}`}
            onClick={() => test.mutate()}
          >
            Testar
          </Button>
          {connection.kind === 'PostgreSql' && (
            <Link
              to={`/conexoes/${connection.id}/consulta`}
              aria-label={`Consultar ${connection.name}`}
              className={`${buttonStyles.button} ${buttonStyles.secondary} ${buttonStyles.sm} ${styles.linkButton}`}
            >
              Consultar
            </Link>
          )}
          {connection.kind === 'PostgreSql' && (
            <Link
              to={`/conexoes/${connection.id}/estrutura`}
              aria-label={`Estrutura de ${connection.name}`}
              className={`${buttonStyles.button} ${buttonStyles.secondary} ${buttonStyles.sm} ${styles.linkButton}`}
            >
              Estrutura
            </Link>
          )}
          <Link
            to={`/conexoes/${connection.id}/editar`}
            aria-label={`Editar ${connection.name}`}
            className={`${buttonStyles.button} ${buttonStyles.secondary} ${buttonStyles.sm} ${styles.linkButton}`}
          >
            Editar
          </Link>
          <Button
            variant="ghost"
            size="sm"
            aria-label={`Remover ${connection.name}`}
            onClick={() => onRemove(connection)}
          >
            Remover
          </Button>
        </div>
      </div>
      <TestResult status={test.data?.status} />
      <ErrorMessage error={test.error} />
    </li>
  );
}

export default function ConnectionsPage() {
  const {
    data: connections,
    error,
    isPending,
  } = useQuery({
    queryKey: CONNECTIONS_QUERY_KEY,
    queryFn: ({ signal }) => listConnections(signal),
  });
  const hasConnections = connections?.length > 0;
  const [removing, setRemoving] = useState(null);
  const [goneError, setGoneError] = useState(null);

  const askRemoval = (connection) => {
    setGoneError(null);
    setRemoving(connection);
  };

  return (
    <>
      <PageHeader
        title="Conexões"
        description="Bancos de dados disponíveis para consulta."
        actions={hasConnections ? <NewConnectionLink /> : null}
      />
      {isPending && <Spinner size={28} />}
      <ErrorMessage error={error} />
      <ErrorMessage error={goneError} />
      {connections?.length === 0 && (
        <EmptyState
          icon={Database}
          title="Nenhuma conexão cadastrada"
          description="Conecte um banco PostgreSQL ou SQL Server com um usuário somente leitura."
        >
          <NewConnectionLink />
        </EmptyState>
      )}
      {hasConnections && (
        <ul className={styles.list}>
          {connections.map((connection) => (
            <ConnectionItem
              key={connection.id}
              connection={connection}
              onRemove={askRemoval}
              onGone={setGoneError}
            />
          ))}
        </ul>
      )}
      {removing && (
        <DeleteConnectionModal
          connection={removing}
          onClose={() => setRemoving(null)}
          onGone={setGoneError}
        />
      )}
    </>
  );
}
