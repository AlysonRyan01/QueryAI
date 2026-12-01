import { describe, expect, it } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ok, renderApp } from '../../test/renderApp.jsx';
import { chatApi, RESULT } from './chatTestApi.js';
import { exchange, SAVED, savedApi } from './savedTestApi.js';

function open(change = {}, options = {}) {
  const detail = { ...SAVED, ...change };
  const saved = savedApi({ detail, execution: () => ok(RESULT[1]), ...options });
  const api = chatApi({ extra: saved.handler });
  const utils = renderApp('/chat/v9', api.handler);
  return { ...utils, saved, user: userEvent.setup() };
}

describe('reopened conversation', () => {
  it('shows the texts without any table and runs nothing', async () => {
    const { saved } = open();

    expect(await screen.findByText('São Paulo lidera.')).toBeInTheDocument();
    expect(screen.getByText('clientes por estado?')).toBeInTheDocument();
    expect(screen.getByText('Explicação gerada por IA')).toBeInTheDocument();
    expect(screen.getByText('SQL', { selector: 'summary' })).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
    expect(screen.getByText('Os dados podem ter mudado desde esta resposta.')).toBeInTheDocument();
    expect(saved.executions).toHaveLength(0);
  });

  it('gets the table again on request, linked to the question', async () => {
    const { user, saved } = open();

    await user.click(await screen.findByRole('button', { name: 'Mostrar resultado' }));

    expect(await screen.findByRole('table')).toBeInTheDocument();
    expect(saved.executions[0].body).toEqual({
      statement: 'SELECT estado FROM loja.clientes',
      questionId: 'q9',
    });
  });

  it('shows a refusal when the statement is no longer allowed', async () => {
    const { user } = open(
      {},
      {
        execution: () =>
          ok({
            ...RESULT[1],
            status: 'Rejected',
            columns: [],
            rows: [],
            rejection: { code: 'item_blocked', message: 'Agora bloqueado', item: 'loja.x' },
          }),
      },
    );

    await user.click(await screen.findByRole('button', { name: 'Mostrar resultado' }));

    expect(await screen.findByText('Agora bloqueado')).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('stops the execution when the screen is left', async () => {
    const { user, saved, router } = open(
      {},
      {
        execution: (init) =>
          new Promise((_, reject) => {
            init.signal.addEventListener('abort', () =>
              reject(new DOMException('Aborted', 'AbortError')),
            );
          }),
      },
    );
    await user.click(await screen.findByRole('button', { name: 'Mostrar resultado' }));

    await user.click(screen.getByRole('link', { name: 'Conexões' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/conexoes'));
    expect(saved.executions[0].signal.aborted).toBe(true);
  });

  it('only allows reading when the connection was removed', async () => {
    open({ connectionExists: false });

    expect(
      await screen.findByText(
        'A conexão desta conversa foi removida. Você pode ler e apagar a conversa.',
      ),
    ).toBeInTheDocument();
    expect(screen.queryByLabelText('Mensagem')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Mostrar resultado' })).not.toBeInTheDocument();
  });

  it.each([
    [
      { explanationStatus: 'Generated', rowsExplained: 50, rowCount: 80 },
      'A explicação considerou apenas as primeiras 50 linhas do resultado.',
    ],
    [
      { explanationStatus: 'Generated', rowsExplained: 5, rowCount: 5, resultTruncated: true },
      'A explicação considerou apenas as primeiras 5 linhas do resultado.',
    ],
    [{ explanationStatus: 'Disabled', explanation: null }, 'Explicação desligada.'],
    [{ explanationStatus: 'NoRows', explanation: null }, 'Nenhum resultado encontrado.'],
    [{ explanationStatus: 'Unavailable', explanation: null }, 'A explicação não pôde ser gerada.'],
    [{ explanationStatus: 'Cancelled', explanation: null }, 'Explicação cancelada.'],
    [
      {
        status: 'OffTopic',
        sql: null,
        explanationStatus: 'None',
        explanation: null,
        message: 'Só respondo perguntas sobre os dados desta conexão.',
      },
      'Só respondo perguntas sobre os dados desta conexão.',
    ],
    [
      { status: 'Pending', sql: null, explanationStatus: 'None', explanation: null },
      'Resposta interrompida.',
    ],
  ])('shows the saved state %#', async (change, message) => {
    open({ exchanges: [exchange(change)] });

    expect(await screen.findByText(message)).toBeInTheDocument();
  });
});
