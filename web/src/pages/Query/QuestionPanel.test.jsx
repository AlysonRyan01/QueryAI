import { describe, expect, it } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, renderApp } from '../../test/renderApp.jsx';

const SETTINGS = {
  configured: true,
  dataCollectionAllowed: false,
  models: [
    { id: 'm1', modelId: 'p/padrao', name: 'Padrão', isDefault: true, structuredOutput: true },
  ],
  limits: { perMinute: 10, perDay: 200 },
};

const ANSWER = {
  recordId: 'q1',
  status: 'Answered',
  code: null,
  message: null,
  sql: 'SELECT 1',
  explanation: null,
  model: 'p/padrao',
  inputTokens: 10,
  outputTokens: 5,
  cost: 0,
  durationMs: 100,
  retryAtUtc: null,
};

const EXECUTION = {
  recordId: 'r1',
  status: 'Succeeded',
  rejection: null,
  message: null,
  columns: ['um'],
  rows: [['1']],
  truncated: false,
  durationMs: 1,
  executedStatement: 'SELECT 1',
};

function api({ settings = SETTINGS, answer = ANSWER, execution = EXECUTION, hang } = {}) {
  const calls = [];
  const hanging = (init) =>
    new Promise((_, reject) => {
      init.signal.addEventListener('abort', () =>
        reject(new DOMException('Aborted', 'AbortError')),
      );
    });
  const handler = (url, init) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/connections') return ok([]);
    if (url === '/api/connections/c1') return ok({ id: 'c1', name: 'Loja', kind: 'PostgreSql' });
    if (url === '/api/connections/c1/structure')
      return ok({ readAtUtc: '2026-11-30T12:00:00Z', outdated: false, objects: [] });
    if (url === '/api/ai') return ok(settings);
    if (url === '/api/connections/c1/questions' || url === '/api/connections/c1/queries') {
      calls.push({ url, body: JSON.parse(init.body), signal: init.signal });
      const phase = url.endsWith('questions') ? 'question' : 'execution';
      if (hang === phase) return hanging(init);
      return ok(phase === 'question' ? answer : execution);
    }
    return undefined;
  };
  return { handler, calls };
}

async function ask(user, text = 'quantos clientes?') {
  await user.type(await screen.findByLabelText('Pergunta'), text);
  await waitFor(() => expect(screen.getByRole('button', { name: 'Perguntar' })).toBeEnabled());
  await user.click(screen.getByRole('button', { name: 'Perguntar' }));
}

function open(options) {
  const { handler, calls } = api(options);
  const utils = renderApp('/conexoes/c1/consulta', handler);
  return { ...utils, calls, user: userEvent.setup() };
}

describe('question panel', () => {
  it('warns about what is sent and asks for at most 2000 characters', async () => {
    open();

    expect(await screen.findByLabelText('Pergunta')).toHaveAttribute('maxlength', '2000');
    expect(
      screen.getByText(
        'A pergunta, como você escrever, e os nomes das tabelas e colunas liberadas são enviados ao OpenRouter e ao provedor do modelo.',
      ),
    ).toBeInTheDocument();
    expect(screen.queryByText(/A coleta de dados está permitida/)).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Perguntar' })).toBeDisabled();
  });

  it('warns when data collection is allowed', async () => {
    open({ settings: { ...SETTINGS, dataCollectionAllowed: true } });

    expect(
      await screen.findByText(
        'A coleta de dados está permitida: o provedor pode guardar o que for enviado e usar em treinamento.',
      ),
    ).toBeInTheDocument();
  });

  it('fills the statement, runs it linked to the question and shows the result', async () => {
    const { user, calls } = open();

    await ask(user);

    expect(await screen.findByRole('table')).toBeInTheDocument();
    expect(screen.getByLabelText('Consulta SQL')).toHaveValue('SELECT 1');
    expect(calls.map((c) => c.body)).toEqual([
      { question: 'quantos clientes?', modelId: 'm1' },
      { statement: 'SELECT 1', questionId: 'q1' },
    ]);
  });

  it('shows the model and the consumption of the answer', async () => {
    const { user } = open({
      answer: { ...ANSWER, inputTokens: 1000, outputTokens: 234, cost: 0.00075 },
    });

    await ask(user);

    expect(
      await screen.findByText('Modelo p/padrao · 1.234 tokens · 0,00075 créditos'),
    ).toBeInTheDocument();
  });

  it('does not show consumption when nothing was sent', async () => {
    const { user } = open({
      answer: {
        ...ANSWER,
        status: 'Refused',
        code: 'nothing_released',
        sql: null,
        model: null,
        inputTokens: 0,
        outputTokens: 0,
        message: 'Nada liberado',
      },
    });

    await ask(user);

    expect(await screen.findByText('Nada liberado')).toBeInTheDocument();
    expect(screen.queryByText(/^Modelo p/)).not.toBeInTheDocument();
  });

  it('shows when it is possible to try again', async () => {
    const retryAtUtc = '2026-12-01T00:00:00Z';
    const { user } = open({
      answer: {
        ...ANSWER,
        status: 'LimitReached',
        code: 'per_day',
        sql: null,
        model: null,
        inputTokens: 0,
        outputTokens: 0,
        message: 'Limite diário',
        retryAtUtc,
      },
    });

    await ask(user);

    const when = new Date(retryAtUtc).toLocaleString('pt-BR', {
      dateStyle: 'short',
      timeStyle: 'medium',
    });
    expect(await screen.findByText(`Tente novamente a partir de ${when}.`)).toBeInTheDocument();
  });

  it('offers the listed models with the default selected', async () => {
    const models = [
      { id: 'm0', modelId: 'p/outro', name: 'Outro', isDefault: false, structuredOutput: false },
      ...SETTINGS.models,
    ];
    const { user, calls } = open({ settings: { ...SETTINGS, models } });
    const select = await screen.findByLabelText('Modelo');
    expect(select).toHaveValue('m1');
    expect(
      screen.getByRole('option', { name: 'Outro (sem formato garantido)' }),
    ).toBeInTheDocument();

    await user.selectOptions(select, 'm0');
    await ask(user);

    await waitFor(() => expect(calls[0]?.body.modelId).toBe('m0'));
  });

  it('asks with the keyboard', async () => {
    const { user, calls } = open();
    await user.type(await screen.findByLabelText('Pergunta'), 'oi');
    await waitFor(() => expect(screen.getByRole('button', { name: 'Perguntar' })).toBeEnabled());

    await user.keyboard('{Control>}{Enter}{/Control}');

    expect(await screen.findByRole('table')).toBeInTheDocument();
    expect(calls).toHaveLength(2);
  });

  it('keeps the generated statement visible when it is refused', async () => {
    const { user } = open({
      execution: {
        ...EXECUTION,
        status: 'Rejected',
        rows: [],
        columns: [],
        executedStatement: null,
        message: 'Recusado pelo teste',
        rejection: { code: 'item_blocked', message: 'Recusado pelo teste', item: 'loja.x' },
      },
    });

    await ask(user);

    expect(await screen.findByText('Recusado pelo teste')).toBeInTheDocument();
    expect(screen.getByLabelText('Consulta SQL')).toHaveValue('SELECT 1');
  });

  it('runs a typed statement later without linking it', async () => {
    const { user, calls } = open();
    await ask(user);
    await screen.findByRole('table');

    await user.click(screen.getByRole('button', { name: 'Executar' }));

    await waitFor(() => expect(calls).toHaveLength(3));
    expect(calls[2].body).toEqual({ statement: 'SELECT 1' });
  });

  it('shows the explanation as plain text when there is no answer', async () => {
    const { user, calls } = open({
      answer: {
        ...ANSWER,
        status: 'Unanswerable',
        sql: null,
        explanation: '<b>Não há datas</b>',
      },
    });

    await ask(user);

    expect(await screen.findByText('<b>Não há datas</b>')).toBeInTheDocument();
    expect(calls).toHaveLength(1);
  });

  it.each([
    ['Refused', 'structure_never_read', 'Abrir a estrutura', '/conexoes/c1/estrutura'],
    ['Refused', 'structure_too_large', 'Abrir a estrutura', '/conexoes/c1/estrutura'],
    ['Refused', 'no_model', 'Abrir as configurações', '/configuracoes'],
    ['ProviderFailed', 'model_unavailable', 'Abrir as configurações', '/configuracoes'],
    ['ProviderFailed', 'no_compliant_provider', 'Abrir as configurações', '/configuracoes'],
    ['ProviderFailed', 'no_credits', null, null],
  ])('shows the message of %s %s', async (status, code, link, href) => {
    const { user, calls } = open({
      answer: { ...ANSWER, status, code, sql: null, message: `Falha ${code}` },
    });

    await ask(user);

    expect(await screen.findByText(`Falha ${code}`)).toBeInTheDocument();
    expect(calls).toHaveLength(1);
    if (link) {
      expect(screen.getByRole('link', { name: link })).toHaveAttribute('href', href);
    } else {
      expect(screen.queryByRole('link', { name: /Abrir/ })).not.toBeInTheDocument();
    }
  });

  it('explains how to configure a missing key and keeps the statement usable', async () => {
    const { user } = open({ settings: { ...SETTINGS, configured: false } });

    expect(await screen.findByText(/QUERYAI_OPENROUTER_API_KEY/)).toBeInTheDocument();
    expect(screen.queryByLabelText('Pergunta')).not.toBeInTheDocument();
    await user.type(screen.getByLabelText('Consulta SQL'), 'select 1');
    expect(screen.getByRole('button', { name: 'Executar' })).toBeEnabled();
  });

  it('links to the settings when there is no model', async () => {
    open({ settings: { ...SETTINGS, models: [] } });

    expect(await screen.findByRole('link', { name: 'Adicionar um modelo' })).toHaveAttribute(
      'href',
      '/configuracoes',
    );
  });

  it.each(['question', 'execution'])(
    'cancels during the %s without running more',
    async (phase) => {
      const { user, calls } = open({ hang: phase });
      await ask(user);
      await screen.findByText(phase === 'question' ? 'Consultando a IA...' : 'Executando...');

      await user.click(screen.getByRole('button', { name: 'Cancelar' }));

      expect(await screen.findByText(/cancelada\./)).toBeInTheDocument();
      expect(calls.at(-1).signal.aborted).toBe(true);
      expect(calls).toHaveLength(phase === 'question' ? 1 : 2);
      expect(screen.getByRole('button', { name: 'Perguntar' })).toBeEnabled();
    },
  );

  it('cancels when the screen is left', async () => {
    const { user, calls, router } = open({ hang: 'question' });
    await ask(user);
    await screen.findByText('Consultando a IA...');

    await user.click(screen.getByRole('link', { name: 'Voltar para as conexões' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/conexoes'));
    expect(calls[0].signal.aborted).toBe(true);
    expect(calls).toHaveLength(1);
  });
});
