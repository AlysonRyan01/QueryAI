import { describe, expect, it } from 'vitest';
import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, problem, renderApp } from '../../test/renderApp.jsx';

const CONNECTIONS = [
  {
    id: 'c1',
    name: 'Vendas',
    description: 'Base de vendas',
    kind: 'PostgreSql',
    host: 'db.local',
    port: 5432,
    database: 'vendas',
    username: 'leitor',
    useEncryption: true,
  },
  {
    id: 'c2',
    name: 'Financeiro',
    description: null,
    kind: 'PostgreSql',
    host: 'outro.local',
    port: 6432,
    database: 'financeiro',
    username: 'leitor',
    useEncryption: false,
  },
];

function api({ list = () => ok(CONNECTIONS), test } = {}) {
  return (url, init) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/connections' && init.method === 'GET') return list();
    if (url.endsWith('/test') && init.method === 'POST') return test?.(url);
    return undefined;
  };
}

describe('ConnectionsPage', () => {
  it('shows an empty state with a way to add a connection', async () => {
    renderApp('/conexoes', api({ list: () => ok([]) }));

    expect(await screen.findByText('Nenhuma conexão cadastrada')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Nova conexão' })).toHaveAttribute(
      'href',
      '/conexoes/nova',
    );
  });

  it('lists name and destination without a database type', async () => {
    renderApp('/conexoes', api());

    const sales = (await screen.findByRole('heading', { name: 'Vendas' })).closest('li');
    expect(within(sales).getByText('db.local:5432 / vendas')).toBeInTheDocument();
    expect(screen.queryByText('PostgreSQL')).not.toBeInTheDocument();
    expect(screen.queryByText(/SQL Server/)).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Consultar Financeiro' })).toBeInTheDocument();
  });

  it('tests a saved connection and shows the result in its row', async () => {
    const { fetchMock } = renderApp(
      '/conexoes',
      api({ test: () => ok({ status: 'CredentialsUnreadable' }) }),
    );
    const user = userEvent.setup();
    const sales = (await screen.findByRole('heading', { name: 'Vendas' })).closest('li');

    await user.click(within(sales).getByRole('button', { name: 'Testar Vendas' }));

    expect(
      await within(sales).findByText(
        'A senha salva não pode ser lida. Edite a conexão e informe a senha.',
      ),
    ).toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/connections/c1/test',
      expect.objectContaining({ method: 'POST' }),
    );
  });

  it('shows the server error with its trace id', async () => {
    renderApp(
      '/conexoes',
      api({ list: () => problem(500, 'unexpected_error', 'Ocorreu um erro inesperado.') }),
    );

    expect(await screen.findByText(/trace-123/, undefined, { timeout: 5000 })).toBeInTheDocument();
  });
});
