import { useEffect, useRef, useState } from 'react';
import { Link, useParams } from 'react-router';
import { useMutation, useQuery } from '@tanstack/react-query';
import { AI_SETTINGS_QUERY_KEY, getAiSettings } from '../../api/ai.js';
import { CONNECTIONS_QUERY_KEY, getConnection } from '../../api/connections.js';
import { executeStatement } from '../../api/queries.js';
import { askQuestion } from '../../api/questions.js';
import { getStructure, structureQueryKey } from '../../api/structure.js';
import Button from '../../components/Button.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import TextArea from '../../components/TextArea.jsx';
import ViewWarning from '../../components/ViewWarning.jsx';
import ConnectionGone from '../Connections/ConnectionGone.jsx';
import { failureMessage } from './executionMessages.js';
import QuestionPanel from './QuestionPanel.jsx';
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
  const ai = useQuery({
    queryKey: AI_SETTINGS_QUERY_KEY,
    queryFn: ({ signal }) => getAiSettings(signal),
  });
  const running = useRef(null);
  const execution = useMutation({
    mutationFn: ({ text, questionId }) => {
      running.current = new AbortController();
      return executeStatement(connectionId, text, running.current.signal, questionId);
    },
  });
  const asking = useMutation({
    mutationFn: async (input) => {
      const controller = new AbortController();
      running.current = controller;
      const answer = await askQuestion(connectionId, input, controller.signal);
      return { answer, signal: controller.signal };
    },
    onSuccess: ({ answer, signal }) => {
      if (!answer.sql || signal.aborted) return;
      setStatement(answer.sql);
      execution.mutate({ text: answer.sql, questionId: answer.recordId });
    },
  });

  useEffect(() => () => running.current?.abort(), []);

  const cancel = () => running.current?.abort();
  const cancelled = execution.error?.name === 'AbortError';
  const requestError = cancelled ? null : execution.error;

  const fromQuestion = Boolean(execution.variables?.questionId);
  const executingTyped = execution.isPending && !fromQuestion;
  let questionPhase = null;
  if (execution.isPending && fromQuestion) questionPhase = 'execution';
  else if (asking.isPending) questionPhase = 'question';
  const busy = execution.isPending || asking.isPending;

  const canRun = statement.trim().length > 0 && !busy;

  const run = () => {
    if (!canRun) return;
    asking.reset();
    execution.mutate({ text: statement });
  };

  const ask = (input) => {
    execution.reset();
    asking.mutate(input);
  };

  const runWithKeyboard = (event) => {
    if (event.key !== 'Enter' || !(event.ctrlKey || event.metaKey)) return;
    event.preventDefault();
    run();
  };

  const goneError = [connection.error, requestError, asking.error].find(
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
      </p>
      {structure.data && <ViewWarning objects={structure.data.objects} />}
      <QuestionPanel
        connectionId={connectionId}
        settings={ai}
        asking={asking}
        phase={questionPhase}
        busy={busy}
        onAsk={ask}
        onCancel={cancel}
      />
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
        <Button disabled={!canRun} loading={executingTyped} onClick={run}>
          Executar
        </Button>
        {executingTyped && (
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
