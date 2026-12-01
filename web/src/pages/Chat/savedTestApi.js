import { ok, problem } from '../../test/renderApp.jsx';

export const exchange = (change) => ({
  id: 'x9',
  question: 'clientes por estado?',
  status: 'Completed',
  message: null,
  sql: 'SELECT estado FROM loja.clientes',
  questionId: 'q9',
  rowCount: 10,
  resultTruncated: false,
  explanationStatus: 'Generated',
  explanation: 'São Paulo lidera.',
  rowsExplained: 10,
  model: 'p/padrao',
  inputTokens: 100,
  outputTokens: 20,
  cost: 0.0001,
  createdAtUtc: '2026-11-30T12:00:00Z',
  ...change,
});

export const SAVED = {
  id: 'v9',
  title: 'Clientes por estado',
  connectionId: 'c1',
  connectionName: 'Loja',
  connectionExists: true,
  exchanges: [exchange()],
  inputTokens: 100,
  outputTokens: 20,
  cost: 0.0001,
};

const summary = (id, title) => ({
  id,
  title,
  connectionId: 'c1',
  connectionName: 'Loja',
  connectionExists: true,
  updatedAtUtc: '2026-11-30T12:00:00Z',
});

export function savedApi({
  detail = SAVED,
  conversations = [summary('v9', 'Clientes por estado'), summary('v8', 'Produtos sem estoque')],
  execution,
} = {}) {
  let list = conversations;
  let listCalls = 0;
  const deleted = [];
  const executions = [];
  const handler = (url, init) => {
    const method = init.method ?? 'GET';
    if (url === '/api/conversations' && method === 'GET') {
      listCalls += 1;
      return ok(list);
    }
    if (url === `/api/conversations/${detail.id}` && method === 'GET') return ok(detail);
    if (url.startsWith('/api/conversations/') && method === 'GET')
      return problem(404, 'conversation_not_found', 'Conversa não encontrada.');
    if (url.startsWith('/api/conversations/') && method === 'DELETE') {
      const id = url.split('/').at(-1);
      deleted.push(id);
      list = list.filter((item) => item.id !== id);
      return new Response(null, { status: 204 });
    }
    if (url === '/api/connections/c1/queries') {
      executions.push({ body: JSON.parse(init.body), signal: init.signal });
      return execution?.(init);
    }
    return undefined;
  };
  return { handler, deleted, executions, listCalls: () => listCalls };
}
