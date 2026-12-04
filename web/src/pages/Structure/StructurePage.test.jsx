import { describe, expect, it } from 'vitest';
import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, problem, renderApp } from '../../test/renderApp.jsx';

const CONNECTION = {
  id: 'c1',
  name: 'Loja',
  kind: 'PostgreSql',
  host: 'db.local',
  port: 5432,
  database: 'loja',
  username: 'leitor',
  useEncryption: false,
};

const STRUCTURE = {
  readAtUtc: '2026-11-30T15:00:00Z',
  outdated: false,
  objects: [
    {
      id: 'o1',
      schema: 'loja',
      name: 'clientes',
      kind: 'Table',
      isExcluded: false,
      columns: [{ id: 'k1', name: 'email', dataType: 'text', isExcluded: false }],
    },
    {
      id: 'o2',
      schema: 'rh',
      name: 'resumo',
      kind: 'View',
      isExcluded: false,
      columns: [{ id: 'k2', name: 'total', dataType: 'bigint', isExcluded: false }],
    },
  ],
};

const NEVER_READ = { readAtUtc: null, outdated: false, objects: [] };

function api({ structure = () => ok(STRUCTURE), refresh, list } = {}) {
  return (url, init) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/connections' && init.method === 'GET') return ok(list ?? [CONNECTION]);
    if (url === '/api/connections/c1') return ok(CONNECTION);
    if (url === '/api/connections/c1/structure') return structure();
    if (url === '/api/connections/c1/structure/refresh') return refresh?.();
    return undefined;
  };
}

const refreshCalls = (fetchMock) =>
  fetchMock.mock.calls.filter(([url]) => url === '/api/connections/c1/structure/refresh');

describe('StructurePage', () => {
  it('groups objects by schema and shows columns when one is opened', async () => {
    const { fetchMock } = renderApp('/conexoes/c1/estrutura', api());
    const user = userEvent.setup();

    const sales = (await screen.findByRole('heading', { name: 'loja' })).closest('section');
    expect(screen.getByRole('heading', { name: 'rh' })).toBeInTheDocument();
    expect(screen.getByText(/Lida em/)).toBeInTheDocument();
    expect(within(sales).queryByText('email')).not.toBeInTheDocument();

    const toggle = within(sales).getByRole('button', { name: /clientes/ });
    expect(toggle).toHaveAttribute('aria-expanded', 'false');
    await user.click(toggle);

    expect(toggle).toHaveAttribute('aria-expanded', 'true');
    expect(within(sales).getByText('email')).toBeInTheDocument();
    expect(within(sales).getByText('text')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /resumo/ })).toHaveTextContent('Visão');
    expect(refreshCalls(fetchMock)).toHaveLength(0);
  });

  it('reads the database once when there is no copy yet', async () => {
    let read = false;
    const { fetchMock } = renderApp(
      '/conexoes/c1/estrutura',
      api({
        structure: () => ok(read ? STRUCTURE : NEVER_READ),
        refresh: () => {
          read = true;
          return ok({ status: 'Succeeded', summary: null });
        },
      }),
    );

    expect(await screen.findByRole('heading', { name: 'loja' })).toBeInTheDocument();
    expect(refreshCalls(fetchMock)).toHaveLength(1);
  });

  it.each([
    ['CredentialsRejected', 'Usuário ou senha recusados pelo banco.'],
    ['Unreachable', 'Não foi possível alcançar o servidor. Verifique endereço, porta e rede.'],
    [
      'CredentialsUnreadable',
      'A senha salva não pode ser lida. Edite a conexão e informe a senha.',
    ],
    ['TimedOut', 'A leitura passou de 60 segundos e foi interrompida.'],
    ['TooLarge', 'O banco é grande demais para ser lido: mais de 200.000 colunas.'],
    ['Failed', 'Não foi possível ler a estrutura. Revise os dados da conexão.'],
  ])('explains the %s failure and allows trying again', async (status, message) => {
    const { fetchMock } = renderApp(
      '/conexoes/c1/estrutura',
      api({ structure: () => ok(NEVER_READ), refresh: () => ok({ status }) }),
    );
    const user = userEvent.setup();

    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(refreshCalls(fetchMock)).toHaveLength(1);
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }));

    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(refreshCalls(fetchMock)).toHaveLength(2);
  });

  it('reminds about permissions when nothing is readable', async () => {
    renderApp(
      '/conexoes/c1/estrutura',
      api({ structure: () => ok({ ...STRUCTURE, objects: [] }) }),
    );

    expect(await screen.findByText('Nenhuma tabela ou visão legível')).toBeInTheDocument();
    expect(screen.getByText(/permissões do usuário da conexão/)).toBeInTheDocument();
  });

  it('says the connection no longer exists', async () => {
    renderApp(
      '/conexoes/c1/estrutura',
      api({
        structure: () => problem(404, 'connection_not_found', 'A conexão não existe mais.'),
      }),
    );

    expect(await screen.findByText('A conexão não existe mais.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Voltar para as conexões' })).toBeInTheDocument();
  });

  it('is linked from every connection', async () => {
    renderApp(
      '/conexoes',
      api({ list: [CONNECTION, { ...CONNECTION, id: 'c2', name: 'Outro', port: 6432 }] }),
    );

    expect(await screen.findByRole('link', { name: 'Estrutura de Loja' })).toHaveAttribute(
      'href',
      '/conexoes/c1/estrutura',
    );
    expect(screen.getByRole('link', { name: 'Estrutura de Outro' })).toHaveAttribute(
      'href',
      '/conexoes/c2/estrutura',
    );
  });
});
