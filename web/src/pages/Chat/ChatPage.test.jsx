import { describe, expect, it } from 'vitest';
import { act, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { problem, renderApp } from '../../test/renderApp.jsx';
import { chatApi, DONE, EXPLANATION, RESULT, SETTINGS, STARTED, STATEMENT } from './chatTestApi.js';

const QUESTION_NOTICE =
  'A mensagem, como você escrever, e os nomes das tabelas e colunas liberadas são enviados ao OpenRouter e ao provedor do modelo.';
const ROWS_NOTICE =
  'Para explicar, até 50 linhas do resultado são enviadas ao OpenRouter e ao provedor do modelo.';
const COLLECTION_NOTICE =
  'A coleta de dados está permitida: essas linhas podem ser guardadas e usadas em treinamento.';

function open(options, path = '/chat') {
  const api = chatApi(options);
  const utils = renderApp(path, api.handler);
  return { ...utils, ...api, user: userEvent.setup() };
}

async function send(user, text = 'quantos?') {
  await user.type(await screen.findByLabelText('Mensagem'), text);
  await waitFor(() => expect(screen.getByRole('button', { name: 'Enviar' })).toBeEnabled());
  await user.click(screen.getByRole('button', { name: 'Enviar' }));
}

const emit = (stream, ...events) => act(async () => stream().send(...events));

const finish = (stream, ...events) =>
  act(async () => {
    stream().send(...events);
    stream().close();
  });

const before = (first, second) =>
  Boolean(first.compareDocumentPosition(second) & Node.DOCUMENT_POSITION_FOLLOWING);

describe('chat', () => {
  it('warns what is sent before the first message', async () => {
    open();

    expect(await screen.findByText(ROWS_NOTICE)).toBeInTheDocument();
    expect(screen.getByText(QUESTION_NOTICE)).toBeInTheDocument();
    expect(screen.queryByText(COLLECTION_NOTICE)).not.toBeInTheDocument();
    expect(screen.getByLabelText('Mensagem')).toHaveAttribute('maxlength', '2000');
    expect(screen.getByRole('button', { name: 'Enviar' })).toBeDisabled();
  });

  it('warns about training when data collection is allowed', async () => {
    open({ settings: { ...SETTINGS, dataCollectionAllowed: true } });

    expect(await screen.findByText(COLLECTION_NOTICE)).toBeInTheDocument();
  });

  it('does not announce sent rows when the explanation is off', async () => {
    open({ chatSettings: { explanationEnabled: false } });

    expect(await screen.findByText(QUESTION_NOTICE)).toBeInTheDocument();
    await waitFor(() => expect(screen.queryByText(ROWS_NOTICE)).not.toBeInTheDocument());
  });

  it('offers PostgreSQL connections, preselecting the one in the address', async () => {
    open(undefined, '/chat?conexao=c3');

    const select = await screen.findByLabelText('Conexão');
    expect(select).toHaveValue('c3');
    expect(screen.getByRole('option', { name: 'Loja' })).toBeInTheDocument();
    expect(screen.queryByRole('option', { name: 'Antigo' })).not.toBeInTheDocument();
  });

  it('shows the answer only when all of it has arrived', async () => {
    const { user, calls, stream, router } = open();
    await send(user);
    expect(calls[0].url).toBe('/api/conversations');
    expect(calls[0].body).toEqual({ connectionId: 'c1', question: 'quantos?', modelId: 'm1' });
    expect(screen.getByLabelText('Mensagem')).toHaveValue('');
    expect(screen.getByText('quantos?', { selector: 'p' })).toBeInTheDocument();
    expect(screen.getByText('Pensando...')).toBeInTheDocument();

    await emit(stream, STARTED, STATEMENT, RESULT, EXPLANATION, DONE);

    await waitFor(() => expect(router.state.location.pathname).toBe('/chat/v1'));
    expect(screen.getByText('Pensando...')).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
    expect(screen.queryByText('São 42 no total.')).not.toBeInTheDocument();
    expect(screen.queryByText('SQL', { selector: 'summary' })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Cancelar' })).toBeInTheDocument();

    await finish(stream);

    const text = await screen.findByText('São 42 no total.');
    const table = screen.getByRole('table');
    const label = screen.getByText('Explicação gerada por IA');
    const summary = screen.getByText('SQL', { selector: 'summary' });
    expect(before(label, text)).toBe(true);
    expect(before(text, table)).toBe(true);
    expect(before(table, summary)).toBe(true);
    expect(summary.closest('details')).not.toHaveAttribute('open');
    expect(screen.getByText('Modelo p/padrao · 1.234 tokens · 0,00075 créditos')).toBeVisible();
    expect(screen.queryByText('Pensando...')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Cancelar' })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Enviar' })).toBeInTheDocument();
  });

  it('greets before the first message', async () => {
    const { user, stream } = open();
    const greeting = 'O que você quer saber sobre os seus dados?';
    expect(await screen.findByRole('heading', { name: greeting })).toBeInTheDocument();

    await send(user);

    expect(screen.queryByRole('heading', { name: greeting })).not.toBeInTheDocument();
    await finish(stream, STARTED, STATEMENT, RESULT, EXPLANATION, DONE);
  });

  it('continues the same conversation in the next message', async () => {
    const { user, calls, stream } = open();
    await send(user);
    await finish(stream, STARTED, STATEMENT, RESULT, EXPLANATION, DONE);
    await screen.findByText('São 42 no total.');

    await send(user, 'e agora?');

    expect(calls[1].url).toBe('/api/conversations/v1/messages');
    expect(calls[1].body).toEqual({ question: 'e agora?', modelId: 'm1' });
    expect(screen.getByText('quantos?')).toBeInTheDocument();
  });

  it('shows the explanation as plain text with the notice of the rows considered', async () => {
    const { user, stream } = open();
    await send(user);

    await finish(
      stream,
      STARTED,
      STATEMENT,
      RESULT,
      [
        'explanation',
        {
          ...EXPLANATION[1],
          text: '<b>negrito</b>',
          partial: true,
          message: 'A explicação considerou apenas as primeiras 50 linhas do resultado.',
        },
      ],
      DONE,
    );

    expect(await screen.findByText('<b>negrito</b>')).toBeInTheDocument();
    expect(
      screen.getByText('A explicação considerou apenas as primeiras 50 linhas do resultado.'),
    ).toBeInTheDocument();
  });

  it.each([
    ['Unavailable', 'A explicação não pôde ser gerada.'],
    ['NoRows', 'Nenhum resultado encontrado.'],
  ])('keeps the table when the explanation is %s', async (status, message) => {
    const { user, stream } = open();
    await send(user);

    await finish(
      stream,
      STARTED,
      STATEMENT,
      RESULT,
      ['explanation', { status, text: null, rowsExplained: null, partial: false, message }],
      DONE,
    );

    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(screen.getByRole('table')).toBeInTheDocument();
    expect(screen.queryByText('Explicação gerada por IA')).not.toBeInTheDocument();
  });

  it('shows why a statement was refused, with the statement', async () => {
    const { user, stream } = open();
    await send(user);

    await finish(
      stream,
      STARTED,
      STATEMENT,
      [
        'result',
        {
          ...RESULT[1],
          status: 'Rejected',
          columns: [],
          rows: [],
          message: 'Item bloqueado',
          rejection: { code: 'item_blocked', message: 'Item bloqueado', item: 'loja.x' },
        },
      ],
      ['done', { ...DONE[1], status: 'Rejected' }],
    );

    expect(await screen.findByText('Item bloqueado')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Abrir a estrutura' })).toHaveAttribute(
      'href',
      '/conexoes/c1/estrutura',
    );
    expect(screen.getByText('SQL', { selector: 'summary' })).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it.each([
    ['Unanswerable', null, 'Só respondo perguntas sobre os dados desta conexão.', null],
    ['Refused', 'no_model', 'Nenhum modelo definido.', 'Abrir as configurações'],
    ['Refused', 'structure_outdated', 'Estrutura desatualizada.', 'Abrir a estrutura'],
    ['ProviderFailed', 'no_credits', 'Sem créditos.', null],
  ])('shows the message of %s %s without a table', async (status, code, message, link) => {
    const { user, stream } = open();
    await send(user);

    await finish(
      stream,
      STARTED,
      ['statement', { ...STATEMENT[1], status, code, message, sql: null }],
      ['done', { status: 'Refused', inputTokens: 0, outputTokens: 0, cost: 0 }],
    );

    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
    if (link) expect(screen.getByRole('link', { name: link })).toBeInTheDocument();
    else expect(screen.queryByRole('link', { name: /Abrir/ })).not.toBeInTheDocument();
  });

  it('reports a failure in the middle and an interrupted answer', async () => {
    const { user, stream } = open();
    await send(user);
    await finish(stream, STARTED, ['failed', { code: 'internal_error', message: 'Falhou aqui.' }]);
    expect(await screen.findByText('Falhou aqui.')).toBeInTheDocument();

    await send(user, 'outra');
    await finish(stream, STARTED);

    expect(await screen.findByText('A resposta foi interrompida.')).toBeInTheDocument();
  });

  it('shows an ordinary error before the answer', async () => {
    const { user } = open({
      extra: (url, init) =>
        url === '/api/conversations' && init.method === 'POST'
          ? problem(404, 'connection_not_found', 'Conexão não encontrada.')
          : undefined,
    });

    await send(user);

    expect(await screen.findByText('Conexão não encontrada.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Enviar' })).toBeInTheDocument();
  });

  it.each([
    ['generation', [STARTED]],
    ['execution', [STARTED, STATEMENT]],
    ['explanation', [STARTED, STATEMENT, RESULT]],
  ])('cancels during the %s', async (_, events) => {
    const { user, calls, stream } = open();
    await send(user);
    await emit(stream, ...events);

    await user.click(await screen.findByRole('button', { name: 'Cancelar' }));

    expect(await screen.findByText('Resposta cancelada.')).toBeInTheDocument();
    expect(calls[0].signal.aborted).toBe(true);
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
    expect(screen.queryByText('Pensando...')).not.toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    await user.type(screen.getByLabelText('Mensagem'), 'x');
    expect(screen.getByRole('button', { name: 'Enviar' })).toBeEnabled();
  });

  it('cancels when the screen is left', async () => {
    const { user, calls, router } = open();
    await send(user);

    await user.click(screen.getByRole('link', { name: 'Conexões' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/conexoes'));
    expect(calls[0].signal.aborted).toBe(true);
  });

  it('sends with Enter and breaks the line with Shift+Enter', async () => {
    const { user, calls } = open();
    await user.type(await screen.findByLabelText('Mensagem'), 'oi');
    await waitFor(() => expect(screen.getByRole('button', { name: 'Enviar' })).toBeEnabled());

    await user.keyboard('{Shift>}{Enter}{/Shift}tudo');
    expect(screen.getByLabelText('Mensagem')).toHaveValue('oi\ntudo');
    expect(calls).toHaveLength(0);

    await user.keyboard('{Enter}');

    await waitFor(() => expect(calls).toHaveLength(1));
    expect(calls[0].body.question).toBe('oi\ntudo');
  });

  it.each([
    [{ settings: { ...SETTINGS, configured: false } }, /QUERYAI_OPENROUTER_API_KEY/],
    [{ settings: { ...SETTINGS, models: [] } }, /Nenhum modelo definido/],
    [{ connections: [] }, /Cadastre uma conexão PostgreSQL/],
  ])('explains what is missing (%#)', async (options, message) => {
    open(options);

    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(screen.queryByLabelText('Mensagem')).not.toBeInTheDocument();
  });
});
