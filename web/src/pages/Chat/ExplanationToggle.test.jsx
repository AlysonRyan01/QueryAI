import { describe, expect, it } from 'vitest';
import { act, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ok, problem, renderApp } from '../../test/renderApp.jsx';
import { chatApi, DONE, EXPLANATION, RESULT, SETTINGS, STARTED, STATEMENT } from './chatTestApi.js';
import { savedApi } from './savedTestApi.js';

const ROWS_NOTICE = /até 50 linhas do resultado são enviadas/;

function settingsApi({ enabled = true, fail = false } = {}) {
  let explanationEnabled = enabled;
  const saved = [];
  const handler = (url, init) => {
    if (url !== '/api/chat/settings') return undefined;
    if (init.method === 'PUT') {
      saved.push(JSON.parse(init.body));
      if (fail) return problem(500, 'internal_error', 'Não foi possível salvar.');
      explanationEnabled = saved.at(-1).explanationEnabled;
      return new Response(null, { status: 204 });
    }
    return ok({ explanationEnabled });
  };
  return { handler, saved };
}

function open(options, { path = '/chat', settings = SETTINGS, extra } = {}) {
  const preference = settingsApi(options);
  const api = chatApi({
    settings,
    extra: (url, init) => preference.handler(url, init) ?? extra?.(url, init),
  });
  const utils = renderApp(path, api.handler);
  return { ...utils, ...api, preference, user: userEvent.setup() };
}

const toggle = () => screen.findByRole('checkbox', { name: 'Explicar resultados' });

describe('explanation toggle', () => {
  it('turns the explanation off and on, with its notice', async () => {
    const { user, preference } = open(undefined, {
      settings: { ...SETTINGS, dataCollectionAllowed: true },
    });
    expect(await toggle()).toBeChecked();
    expect(screen.getByText(ROWS_NOTICE)).toBeInTheDocument();
    expect(screen.getByText(/podem ser guardadas e usadas em treinamento/)).toBeInTheDocument();

    await user.click(await toggle());

    await waitFor(() => expect(screen.queryByText(ROWS_NOTICE)).not.toBeInTheDocument());
    expect(await toggle()).not.toBeChecked();
    expect(screen.queryByText(/usadas em treinamento/)).not.toBeInTheDocument();
    await waitFor(async () => expect(await toggle()).toBeEnabled());

    await user.click(await toggle());

    expect(await screen.findByText(ROWS_NOTICE)).toBeInTheDocument();
    expect(preference.saved).toEqual([{ explanationEnabled: false }, { explanationEnabled: true }]);
  });

  it('starts off when it was saved off', async () => {
    open({ enabled: false });

    await waitFor(async () => expect(await toggle()).not.toBeChecked());
    expect(screen.queryByText(ROWS_NOTICE)).not.toBeInTheDocument();
  });

  it('stays as it was when saving fails', async () => {
    const { user } = open({ fail: true });
    await waitFor(async () => expect(await toggle()).toBeEnabled());

    await user.click(await toggle());

    expect(await screen.findByText('Não foi possível salvar.')).toBeInTheDocument();
    expect(await toggle()).toBeChecked();
    expect(screen.getByText(ROWS_NOTICE)).toBeInTheDocument();
  });

  it('adds up the consumption of the conversation', async () => {
    const { user, stream } = open();
    const send = async (text) => {
      await user.type(await screen.findByLabelText('Mensagem'), text);
      await user.click(screen.getByRole('button', { name: 'Enviar' }));
      await act(async () => {
        stream().send(STARTED, STATEMENT, RESULT, EXPLANATION, DONE);
        stream().close();
      });
    };
    await send('um');
    expect(
      await screen.findByText('Total da conversa: 1.234 tokens · 0,00075 créditos'),
    ).toBeInTheDocument();

    await send('dois');

    expect(
      await screen.findByText('Total da conversa: 2.468 tokens · 0,0015 créditos'),
    ).toBeInTheDocument();
  });

  it('includes the saved consumption in the total', async () => {
    const saved = savedApi();
    open(undefined, { path: '/chat/v9', extra: saved.handler });

    expect(
      await screen.findByText('Total da conversa: 120 tokens · 0,0001 créditos'),
    ).toBeInTheDocument();
    expect(screen.getByText('Modelo p/padrao · 120 tokens · 0,0001 créditos')).toBeInTheDocument();
  });
});
