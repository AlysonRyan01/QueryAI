import { describe, expect, it } from 'vitest';
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, problem, renderApp } from '../../test/renderApp.jsx';

const CONNECTION = {
  id: 'c1',
  name: 'Vendas',
  description: 'Base de vendas',
  kind: 'SqlServer',
  host: 'sql.local',
  port: 1433,
  database: 'vendas',
  username: 'leitor',
  useEncryption: false,
};

const gone = () => problem(404, 'connection_not_found', 'A conexão não existe mais.');

const noContent = () => new Response(null, { status: 204 });

function api({ get = () => ok(CONNECTION), update, remove, list } = {}) {
  return (url, init) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/connections/c1') {
      if (init.method === 'PUT') return update?.(JSON.parse(init.body));
      if (init.method === 'DELETE') return remove?.();
      return get();
    }
    if (url === '/api/connections') return list ? list() : ok([CONNECTION]);
    return undefined;
  };
}

describe('connection editing', () => {
  it('fills the form with the saved data and an empty password', async () => {
    renderApp('/conexoes/c1/editar', api());

    expect(await screen.findByRole('heading', { name: 'Editar conexão' })).toBeInTheDocument();
    expect(screen.getByLabelText('Nome da conexão')).toHaveValue('Vendas');
    expect(screen.getByLabelText('Descrição (opcional)')).toHaveValue('Base de vendas');
    expect(screen.getByLabelText('Tipo de banco')).toHaveValue('SqlServer');
    expect(screen.getByLabelText('Endereço')).toHaveValue('sql.local');
    expect(screen.getByLabelText('Porta')).toHaveValue('1433');
    expect(screen.getByLabelText('Senha')).toHaveValue('');
    expect(screen.getByLabelText('Conexão criptografada')).not.toBeChecked();
  });

  it('requires the password before saving', async () => {
    const { fetchMock } = renderApp('/conexoes/c1/editar', api());
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Salvar' }));

    expect(screen.getByText('Informe a senha.')).toBeInTheDocument();
    expect(fetchMock).not.toHaveBeenCalledWith(
      '/api/connections/c1',
      expect.objectContaining({ method: 'PUT' }),
    );
  });

  it('saves the changes and returns to the list', async () => {
    let sent;
    const { router } = renderApp(
      '/conexoes/c1/editar',
      api({
        update: (body) => {
          sent = body;
          return ok({ ...CONNECTION, ...body });
        },
      }),
    );
    const user = userEvent.setup();
    await user.type(await screen.findByLabelText('Senha'), 'nova senha');

    await user.click(screen.getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/conexoes'));
    expect(sent).toMatchObject({ name: 'Vendas', password: 'nova senha', port: 1433 });
  });

  it('suggests the other default port when the saved one was the default', async () => {
    renderApp('/conexoes/c1/editar', api());
    const user = userEvent.setup();

    await user.selectOptions(await screen.findByLabelText('Tipo de banco'), 'PostgreSql');

    expect(screen.getByLabelText('Porta')).toHaveValue('5432');
  });

  it('says the connection no longer exists when opening it', async () => {
    renderApp('/conexoes/c1/editar', api({ get: gone }));

    expect(await screen.findByText('A conexão não existe mais.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Voltar para as conexões' })).toHaveAttribute(
      'href',
      '/conexoes',
    );
  });

  it('says the connection no longer exists when saving it', async () => {
    renderApp('/conexoes/c1/editar', api({ update: gone }));
    const user = userEvent.setup();
    await user.type(await screen.findByLabelText('Senha'), 'nova senha');

    await user.click(screen.getByRole('button', { name: 'Salvar' }));

    expect(await screen.findByText('A conexão não existe mais.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Voltar para as conexões' })).toBeInTheDocument();
  });
});

describe('connection removal', () => {
  it('links to the edit page', async () => {
    renderApp('/conexoes', api());

    expect(await screen.findByRole('link', { name: 'Editar Vendas' })).toHaveAttribute(
      'href',
      '/conexoes/c1/editar',
    );
  });

  it('removes only after confirmation', async () => {
    let removed = false;
    const { fetchMock } = renderApp(
      '/conexoes',
      api({
        list: () => ok(removed ? [] : [CONNECTION]),
        remove: () => {
          removed = true;
          return noContent();
        },
      }),
    );
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Remover Vendas' }));
    const dialog = screen.getByRole('dialog', { name: 'Remover conexão' });
    await user.click(within(dialog).getByRole('button', { name: 'Cancelar' }));
    expect(fetchMock).not.toHaveBeenCalledWith(
      '/api/connections/c1',
      expect.objectContaining({ method: 'DELETE' }),
    );

    await user.click(screen.getByRole('button', { name: 'Remover Vendas' }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Remover' }));

    expect(await screen.findByText('Nenhuma conexão cadastrada')).toBeInTheDocument();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('reports a connection already removed elsewhere', async () => {
    let removed = false;
    renderApp(
      '/conexoes',
      api({
        list: () => ok(removed ? [] : [CONNECTION]),
        remove: () => {
          removed = true;
          return gone();
        },
      }),
    );
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Remover Vendas' }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Remover' }));

    expect(await screen.findByText('A conexão não existe mais.')).toBeInTheDocument();
    expect(await screen.findByText('Nenhuma conexão cadastrada')).toBeInTheDocument();
  });
});
