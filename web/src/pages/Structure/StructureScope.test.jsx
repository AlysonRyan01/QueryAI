import { describe, expect, it } from 'vitest';
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, problem, renderApp } from '../../test/renderApp.jsx';

const column = (id, name, isExcluded = false) => ({ id, name, dataType: 'text', isExcluded });

const structure = () => ({
  readAtUtc: '2026-11-30T15:00:00Z',
  outdated: false,
  objects: [
    {
      id: 'o1',
      schema: 'loja',
      name: 'clientes',
      kind: 'Table',
      isExcluded: false,
      columns: [column('k1', 'Email'), column('k2', 'nome', true)],
    },
    {
      id: 'o2',
      schema: 'loja',
      name: 'pedidos',
      kind: 'Table',
      isExcluded: false,
      columns: [column('k3', 'total')],
    },
    {
      id: 'o3',
      schema: 'rh',
      name: 'salarios',
      kind: 'Table',
      isExcluded: false,
      columns: [column('k4', 'valor')],
    },
  ],
});

const noContent = () => new Response(null, { status: 204 });

function api({ put } = {}) {
  const current = structure();
  return (url, init) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/connections/c1') return ok({ id: 'c1', name: 'Loja', kind: 'PostgreSql' });
    if (url === '/api/connections/c1/structure') return ok(current);
    if (init.method === 'PUT') return put?.(url, JSON.parse(init.body), current);
    return undefined;
  };
}

const applying = (url, body, current) => {
  const id = url.split('/').at(-1);
  for (const object of current.objects) {
    if (object.id === id) object.isExcluded = body.isExcluded;
    for (const item of object.columns) if (item.id === id) item.isExcluded = body.isExcluded;
  }
  return noContent();
};

const open = async (user, name) =>
  user.click(await screen.findByRole('button', { name: new RegExp(name) }));

describe('structure scope', () => {
  it('blocks an object, disabling its columns and keeping their own marks', async () => {
    const { fetchMock } = renderApp('/conexoes/c1/estrutura', api({ put: applying }));
    const user = userEvent.setup();
    await open(user, 'clientes');
    const objectBox = screen.getByRole('checkbox', { name: 'Bloquear loja.clientes' });

    await user.click(objectBox);

    await waitFor(() => expect(objectBox).toBeChecked());
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/connections/c1/structure/objects/o1',
      expect.objectContaining({ method: 'PUT', body: JSON.stringify({ isExcluded: true }) }),
    );
    const email = screen.getByRole('checkbox', { name: 'Bloquear loja.clientes.Email' });
    expect(email).toBeDisabled();
    expect(email).not.toBeChecked();
    const name = screen.getByRole('checkbox', { name: 'Bloquear loja.clientes.nome' });
    expect(name).toBeDisabled();
    expect(name).toBeChecked();
    expect(screen.getAllByText('Não consultável').length).toBeGreaterThan(0);

    await user.click(objectBox);

    await waitFor(() => expect(email).toBeEnabled());
    expect(email).not.toBeChecked();
    expect(name).toBeChecked();
  });

  it('blocks a single column', async () => {
    const { fetchMock } = renderApp('/conexoes/c1/estrutura', api({ put: applying }));
    const user = userEvent.setup();
    await open(user, 'pedidos');
    const box = screen.getByRole('checkbox', { name: 'Bloquear loja.pedidos.total' });

    await user.click(box);

    await waitFor(() => expect(box).toBeChecked());
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/connections/c1/structure/columns/k3',
      expect.objectContaining({ method: 'PUT' }),
    );
    expect(screen.getByRole('checkbox', { name: 'Bloquear loja.pedidos' })).not.toBeChecked();
  });

  it('keeps the previous state and shows the error when saving fails', async () => {
    renderApp(
      '/conexoes/c1/estrutura',
      api({ put: () => problem(500, 'unexpected_error', 'Ocorreu um erro inesperado.') }),
    );
    const user = userEvent.setup();
    const box = await screen.findByRole('checkbox', { name: 'Bloquear loja.pedidos' });

    await user.click(box);

    expect(await screen.findByText('Ocorreu um erro inesperado.')).toBeInTheDocument();
    expect(box).not.toBeChecked();
  });

  it('reloads the structure when the item no longer exists', async () => {
    const { fetchMock } = renderApp(
      '/conexoes/c1/estrutura',
      api({
        put: () =>
          problem(404, 'structure_item_not_found', 'Esse item não existe mais na estrutura.'),
      }),
    );
    const user = userEvent.setup();

    await user.click(await screen.findByRole('checkbox', { name: 'Bloquear loja.pedidos' }));

    expect(await screen.findByText('Esse item não existe mais na estrutura.')).toBeInTheDocument();
    await waitFor(() =>
      expect(
        fetchMock.mock.calls.filter(([url]) => url === '/api/connections/c1/structure').length,
      ).toBeGreaterThan(1),
    );
  });

  it('searches schemas, objects and columns ignoring case', async () => {
    renderApp('/conexoes/c1/estrutura', api());
    const user = userEvent.setup();
    const search = await screen.findByLabelText('Buscar');

    await user.type(search, 'EMAIL');

    await waitFor(() =>
      expect(screen.queryByRole('button', { name: /pedidos/ })).not.toBeInTheDocument(),
    );
    const found = screen.getByRole('button', { name: /clientes/ });
    expect(found).toHaveAttribute('aria-expanded', 'true');
    const item = found.closest('li');
    expect(within(item).getByText('Email')).toBeInTheDocument();
    expect(within(item).queryByText('nome')).not.toBeInTheDocument();

    await user.clear(search);
    await user.type(search, 'pedi');
    await waitFor(() =>
      expect(screen.queryByRole('button', { name: /clientes/ })).not.toBeInTheDocument(),
    );
    expect(screen.getByRole('button', { name: /pedidos/ })).toHaveAttribute(
      'aria-expanded',
      'false',
    );

    await user.clear(search);
    await user.type(search, 'rh');
    await waitFor(() =>
      expect(screen.queryByRole('heading', { name: 'loja' })).not.toBeInTheDocument(),
    );
    expect(screen.getByRole('button', { name: /salarios/ })).toBeInTheDocument();

    await user.clear(search);
    await user.type(search, 'nada disso');
    expect(await screen.findByText('Nenhum item encontrado.')).toBeInTheDocument();
  });
});
