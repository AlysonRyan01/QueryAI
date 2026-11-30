import { describe, expect, it } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, problem, renderApp } from '../../test/renderApp.jsx';

const object = (id, name) => ({
  id,
  schema: 'loja',
  name,
  kind: 'Table',
  isExcluded: false,
  columns: [{ id: `${id}-c`, name: 'id', dataType: 'integer', isExcluded: false }],
});

const structure = (objects, outdated = false) => ({
  readAtUtc: '2026-11-30T15:00:00Z',
  outdated,
  objects,
});

const SUMMARY = {
  addedObjects: 1,
  removedObjects: 2,
  addedColumns: 3,
  removedColumns: 4,
  discardedExclusions: ['loja.clientes.email', 'loja.parcial'],
};

function api({ refresh, outdated = false } = {}) {
  let refreshed = false;
  return (url) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/connections/c1') return ok({ id: 'c1', name: 'Loja', kind: 'PostgreSql' });
    if (url === '/api/connections/c1/structure')
      return ok(
        refreshed
          ? structure([object('o1', 'clientes'), object('o2', 'cupons')])
          : structure([object('o1', 'clientes')], outdated),
      );
    if (url === '/api/connections/c1/structure/refresh') {
      const response = refresh();
      refreshed = response.ok;
      return response;
    }
    return undefined;
  };
}

const update = async () => {
  const user = userEvent.setup();
  await user.click(await screen.findByRole('button', { name: 'Atualizar' }));
};

describe('structure refresh', () => {
  it('updates the copy and summarizes what changed', async () => {
    renderApp(
      '/conexoes/c1/estrutura',
      api({ refresh: () => ok({ status: 'Succeeded', summary: SUMMARY }) }),
    );

    await update();

    expect(await screen.findByText('Estrutura atualizada.')).toBeInTheDocument();
    expect(screen.getByText('Tabelas e visões: 1 adicionadas, 2 removidas.')).toBeInTheDocument();
    expect(screen.getByText('Colunas: 3 adicionadas, 4 removidas.')).toBeInTheDocument();
    expect(screen.getByText('loja.clientes.email')).toBeInTheDocument();
    expect(screen.getByText('loja.parcial')).toBeInTheDocument();
    expect(await screen.findByRole('button', { name: /cupons/ })).toBeInTheDocument();
  });

  it('says when no block was discarded', async () => {
    renderApp(
      '/conexoes/c1/estrutura',
      api({
        refresh: () =>
          ok({ status: 'Succeeded', summary: { ...SUMMARY, discardedExclusions: [] } }),
      }),
    );

    await update();

    expect(await screen.findByText('Nenhum bloqueio foi descartado.')).toBeInTheDocument();
  });

  it('keeps the copy when the refresh fails', async () => {
    renderApp('/conexoes/c1/estrutura', api({ refresh: () => ok({ status: 'Unreachable' }) }));

    await update();

    expect(
      await screen.findByText(
        'Não foi possível alcançar o servidor. Verifique endereço, porta e rede.',
      ),
    ).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /clientes/ })).toBeInTheDocument();
    expect(screen.queryByText('Estrutura atualizada.')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Tentar novamente' })).not.toBeInTheDocument();
  });

  it('warns that the structure is outdated until it is updated', async () => {
    renderApp(
      '/conexoes/c1/estrutura',
      api({ outdated: true, refresh: () => ok({ status: 'Succeeded', summary: SUMMARY }) }),
    );

    expect(await screen.findByText(/A estrutura está desatualizada/)).toBeInTheDocument();
    await update();

    await waitFor(() =>
      expect(screen.queryByText(/A estrutura está desatualizada/)).not.toBeInTheDocument(),
    );
  });

  it('explains a concurrent change and reloads', async () => {
    const { fetchMock } = renderApp(
      '/conexoes/c1/estrutura',
      api({
        refresh: () =>
          problem(
            409,
            'structure_changed',
            'A estrutura ou a conexão mudou. Recarregue e tente novamente.',
          ),
      }),
    );

    await update();

    expect(
      await screen.findByText('A estrutura ou a conexão mudou. Recarregue e tente novamente.'),
    ).toBeInTheDocument();
    await waitFor(() =>
      expect(
        fetchMock.mock.calls.filter(([url]) => url === '/api/connections/c1/structure').length,
      ).toBeGreaterThan(1),
    );
  });
});
