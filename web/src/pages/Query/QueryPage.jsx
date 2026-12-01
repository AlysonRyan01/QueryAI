import { useEffect, useRef, useState } from 'react';
import { Link, useParams } from 'react-router';
import { useMutation, useQuery } from '@tanstack/react-query';
import { CONNECTIONS_QUERY_KEY, getConnection } from '../../api/connections.js';
import { executeStatement } from '../../api/queries.js';
import { getStructure, structureQueryKey } from '../../api/structure.js';
import Button from '../../components/Button.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import TextArea from '../../components/TextArea.jsx';
import ViewWarning from '../../components/ViewWarning.jsx';
import ConnectionGone from '../Connections/ConnectionGone.jsx';
import { failureMessage } from './executionMessages.js';
import RejectionNotice from './RejectionNotice.jsx';
import ResultTable from './ResultTable.jsx';
import styles from './QueryPage.module.css';

function QueryView({ connectionId }) {
  const [statement, setStatement] = useState('');
  const connection = useQuery({
    queryKey: [...CONNECTIONS_QUERY_KEY, connectionId],
    queryFn: ({ signal }) => getConnection(connectionId, signal),
  });
  const structure = useQuery({
    queryKey: structureQueryKey(connectionId),
    queryFn: ({ signal }) => getStructure(connectionId, signal),
  });
  const running = useRef(null);
  const execution = useMutation({
    mutationFn: (text) => {
      running.current = new AbortController();
      return executeStatement(connectionId, text, running.current.signal);
    },
  });

  useEffect(() => () => running.current?.abort(), []);

  const cancel = () => running.current?.abort();
  const cancelled = execution.error?.name === 'AbortError';
  const requestError = cancelled ? null : execution.error;

  const canRun = statement.trim().length > 0 && !execution.isPending;

  const run = () => {
    if (canRun) execution.mutate(statement);
  };

  const runWithKeyboard = (event) => {
    if (event.key !== 'Enter' || !(event.ctrlKey || event.metaKey)) return;
    event.preventDefault();
    run();
  };

  const goneError = [connection.error, requestError].find(
    (error) => error?.code === 'connection_not_found',
  );
  if (goneError) return <ConnectionGone error={goneError} />;

  const result = execution.data;

  return (
    <>
      <PageHeader
        title="Consultar"
        description={connection.data ? `Conexão ${connection.data.name}` : null}
      />
      <p className={styles.back}>
        <Link to="/conexoes">Voltar para as conexões</Link>
        {' · '}
        <Link to={`/chat?conexao=${connectionId}`}>Perguntar no chat</Link>
      </p>
      {structure.data && <ViewWarning objects={structure.data.objects} />}
      <TextArea
        label="Consulta SQL"
        rows={8}
        maxLength={20000}
        spellCheck={false}
        autoComplete="off"
        placeholder="SELECT * FROM schema.tabela"
        className={styles.editor}
        value={statement}
        onChange={(event) => setStatement(event.target.value)}
        onKeyDown={runWithKeyboard}
      />
      <div className={styles.actions}>
        <Button disabled={!canRun} loading={execution.isPending} onClick={run}>
          Executar
        </Button>
        {execution.isPending && (
          <Button variant="secondary" onClick={cancel}>
            Cancelar
          </Button>
        )}
        <span className={styles.hint}>Ctrl+Enter também executa.</span>
      </div>
      {cancelled && (
        <p className={styles.meta} role="status">
          Execução cancelada.
        </p>
      )}
      <ErrorMessage error={requestError} />
      <ErrorMessage message={failureMessage(result)} />
      {result?.rejection && (
        <RejectionNotice rejection={result.rejection} connectionId={connectionId} />
      )}
      {result?.status === 'Succeeded' && <ResultTable result={result} />}
      {result?.executedStatement && (
        <details className={styles.executed}>
          <summary>Comando executado</summary>
          <pre>{result.executedStatement}</pre>
        </details>
      )}
    </>
  );
}

export default function QueryPage() {
  const { id } = useParams();
  return <QueryView key={id} connectionId={id} />;
}
