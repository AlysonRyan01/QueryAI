import { describe, expect, it } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, renderApp } from '../../test/renderApp.jsx';

const SUCCESS = {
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

function slowApi() {
  const signals = [];
  const handler = (url, init) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/connections') return ok([]);
    if (url === '/api/connections/c1') return ok({ id: 'c1', name: 'Loja', kind: 'PostgreSql' });
    if (url === '/api/connections/c1/structure')
      return ok({ readAtUtc: '2026-11-30T12:00:00Z', outdated: false, objects: [] });
    if (url === '/api/connections/c1/queries') {
      signals.push(init.signal);
      if (signals.length > 1) return ok(SUCCESS);
      return new Promise((_, reject) => {
        init.signal.addEventListener('abort', () =>
          reject(new DOMException('Aborted', 'AbortError')),
        );
      });
    }
    return undefined;
  };
  return { handler, signals };
}

async function start(user) {
  await user.type(await screen.findByLabelText('Consulta SQL'), 'select 1');
  await user.click(screen.getByRole('button', { name: 'Executar' }));
}

describe('query cancellation', () => {
  it('offers to cancel only while running', async () => {
    const { handler } = slowApi();
    renderApp('/conexoes/c1/consulta', handler);
    const user = userEvent.setup();
    await screen.findByLabelText('Consulta SQL');
    expect(screen.queryByRole('button', { name: 'Cancelar' })).not.toBeInTheDocument();

    await start(user);

    expect(await screen.findByRole('button', { name: 'Cancelar' })).toBeEnabled();
    expect(screen.getByRole('button', { name: /Executar/ })).toBeDisabled();
  });

  it('aborts the request and allows another execution', async () => {
    const { handler, signals } = slowApi();
    renderApp('/conexoes/c1/consulta', handler);
    const user = userEvent.setup();
    await start(user);

    await user.click(await screen.findByRole('button', { name: 'Cancelar' }));

    expect(await screen.findByText('Execução cancelada.')).toBeInTheDocument();
    expect(signals[0].aborted).toBe(true);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Cancelar' })).not.toBeInTheDocument();
    expect(screen.getByLabelText('Consulta SQL')).toHaveValue('select 1');

    await user.click(screen.getByRole('button', { name: 'Executar' }));

    expect(await screen.findByRole('table')).toBeInTheDocument();
    expect(screen.queryByText('Execução cancelada.')).not.toBeInTheDocument();
  });

  it('cancels when the screen is left', async () => {
    const { handler, signals } = slowApi();
    const { router } = renderApp('/conexoes/c1/consulta', handler);
    const user = userEvent.setup();
    await start(user);
    await screen.findByRole('button', { name: 'Cancelar' });

    await user.click(screen.getByRole('link', { name: 'Voltar para as conexões' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/conexoes'));
    expect(signals[0].aborted).toBe(true);
  });
});
