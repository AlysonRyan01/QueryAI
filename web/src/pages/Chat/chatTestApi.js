import { ACCOUNT, ok } from '../../test/renderApp.jsx';

const encoder = new TextEncoder();

export const SETTINGS = {
  configured: true,
  dataCollectionAllowed: false,
  models: [
    { id: 'm1', modelId: 'p/padrao', name: 'Padrão', isDefault: true, structuredOutput: true },
  ],
  limits: { perMinute: 10, perDay: 200 },
};

export const CONNECTIONS = [
  { id: 'c1', name: 'Loja', kind: 'PostgreSql' },
  { id: 'c2', name: 'Antigo', kind: 'SqlServer' },
  { id: 'c3', name: 'Outra', kind: 'PostgreSql' },
];

export const STARTED = ['started', { conversationId: 'v1', exchangeId: 'x1', title: 'quantos?' }];

export const STATEMENT = [
  'statement',
  {
    status: 'Answered',
    code: null,
    message: null,
    sql: 'SELECT 1',
    questionId: 'q1',
    model: 'p/padrao',
    retryAtUtc: null,
  },
];

export const RESULT = [
  'result',
  {
    recordId: 'r1',
    status: 'Succeeded',
    rejection: null,
    message: null,
    columns: ['total'],
    rows: [['42']],
    truncated: false,
    durationMs: 3,
    executedStatement: 'SELECT 1',
  },
];

export const EXPLANATION = [
  'explanation',
  {
    status: 'Generated',
    text: 'São 42 no total.',
    rowsExplained: 1,
    partial: false,
    message: null,
  },
];

export const DONE = [
  'done',
  { status: 'Completed', inputTokens: 1000, outputTokens: 234, cost: 0.00075 },
];

export function chatApi({
  settings = SETTINGS,
  connections = CONNECTIONS,
  chatSettings = { explanationEnabled: true },
  extra,
} = {}) {
  const calls = [];
  let push;
  const handler = (url, init) => {
    const method = init.method ?? 'GET';
    const custom = extra?.(url, init);
    if (custom) return custom;
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/ai') return ok(settings);
    if (url === '/api/connections') return ok(connections);
    if (url === '/api/chat/settings') return ok(chatSettings);
    if (url === '/api/conversations' && method === 'GET') return ok([]);
    if (method === 'POST' && url.startsWith('/api/conversations')) {
      const call = { url, body: JSON.parse(init.body), signal: init.signal };
      calls.push(call);
      const body = new ReadableStream({
        start(controller) {
          push = {
            send: (...events) =>
              events.forEach(([name, data]) =>
                controller.enqueue(
                  encoder.encode(`event: ${name}\ndata: ${JSON.stringify(data)}\n\n`),
                ),
              ),
            close: () => controller.close(),
          };
          init.signal.addEventListener('abort', () =>
            controller.error(new DOMException('Aborted', 'AbortError')),
          );
        },
      });
      return new Response(body, { status: 200, headers: { 'content-type': 'text/event-stream' } });
    }
    return undefined;
  };
  return { handler, calls, stream: () => push };
}
