import { describe, expect, it } from 'vitest';
import { screen, waitFor, within } from '@testing-library/react';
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

const SUCCESS = {
  recordId: 'r1',
  status: 'Succeeded',
  rejection: null,
  message: null,
  columns: ['nome', 'apelido'],
  rows: [
    ['Ana', null],
    ['Bruno', ''],
  ],
  truncated: false,
  durationMs: 42,
  executedStatement: 'SELECT nome FROM (SELECT nome FROM loja.clientes) clientes',
};

function api({ execute = () => ok(SUCCESS), list } = {}) {
  return (url, init) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/connections' && init.method === 'GET') return ok(list ?? [CONNECTION]);
    if (url === '/api/connections/c1') return ok(CONNECTION);
    if (url === '/api/connections/c1/structure')
      return ok({ readAtUtc: '2026-11-30T12:00:00Z', outdated: false, objects: [] });
    if (url === '/api/connections/c1/queries') return execute(JSON.parse(init.body), init);
    return undefined;
  };
}

const calls = (fetchMock) =>
  fetchMock.mock.calls.filter(([url]) => url === '/api/connections/c1/queries');

async function write(user, text = 'select 1') {
  await user.type(await screen.findByLabelText('Consulta SQL'), text);
}

describe('QueryPage', () => {
  it('offers to ask in the chat and has no question panel', async () => {
    renderApp('/conexoes/c1/consulta', api());

    expect(await screen.findByRole('link', { name: 'Perguntar no chat' })).toHaveAttribute(
      'href',
      '/chat?conexao=c1',
    );
    expect(screen.queryByLabelText('Pergunta')).not.toBeInTheDocument();
  });

  it('runs the statement with the button and shows the result', async () => {
    let sent;
    renderApp(
      '/conexoes/c1/consulta',
      api({
        execute: (body) => {
          sent = body;
          return ok(SUCCESS);
        },
      }),
    );
    const user = userEvent.setup();
    await write(user, 'select nome from loja.clientes');

    await user.click(screen.getByRole('button', { name: 'Executar' }));

    const table = await screen.findByRole('table');
    expect(sent).toEqual({ statement: 'select nome from loja.clientes' });
    expect(within(table).getByRole('columnheader', { name: 'nome' })).toBeInTheDocument();
    expect(within(table).getByText('Ana')).toBeInTheDocument();
    expect(within(table).getAllByText('NULL')).toHaveLength(1);
    expect(screen.getByText('2 linhas em 42 ms')).toBeInTheDocument();
    expect(screen.queryByText(/foi cortado/)).not.toBeInTheDocument();
  });

  it('runs with Ctrl+Enter', async () => {
    const { fetchMock } = renderApp('/conexoes/c1/consulta', api());
    const user = userEvent.setup();
    await write(user);

    await user.keyboard('{Control>}{Enter}{/Control}');

    expect(await screen.findByRole('table')).toBeInTheDocument();
    expect(calls(fetchMock)).toHaveLength(1);
  });

  it('does not run an empty statement', async () => {
    const { fetchMock } = renderApp('/conexoes/c1/consulta', api());
    const user = userEvent.setup();
    const field = await screen.findByLabelText('Consulta SQL');
    expect(screen.getByRole('button', { name: 'Executar' })).toBeDisabled();

    await user.type(field, '   ');
    await user.keyboard('{Control>}{Enter}{/Control}');

    expect(screen.getByRole('button', { name: 'Executar' })).toBeDisabled();
    expect(calls(fetchMock)).toHaveLength(0);
  });

  it('shows the executed statement collapsed', async () => {
    renderApp('/conexoes/c1/consulta', api());
    const user = userEvent.setup();
    await write(user);
    await user.click(screen.getByRole('button', { name: 'Executar' }));

    const summary = await screen.findByText('Comando executado');

    expect(summary.closest('details')).not.toHaveAttribute('open');
    expect(summary.closest('details')).toHaveTextContent(SUCCESS.executedStatement);
  });

  it('warns about a cut result and keeps the columns of an empty one', async () => {
    let first = true;
    renderApp(
      '/conexoes/c1/consulta',
      api({
        execute: () => {
          const result = first ? { ...SUCCESS, truncated: true } : { ...SUCCESS, rows: [] };
          first = false;
          return ok(result);
        },
      }),
    );
    const user = userEvent.setup();
    await write(user);
    await user.click(screen.getByRole('button', { name: 'Executar' }));
    expect(await screen.findByText(/O resultado foi cortado/)).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Executar' }));

    expect(await screen.findByText('Nenhuma linha encontrada.')).toBeInTheDocument();
    expect(screen.getByRole('columnheader', { name: 'apelido' })).toBeInTheDocument();
  });

  it.each([
    ['CredentialsRejected', 'Usuário ou senha recusados pelo banco.'],
    ['Unreachable', 'Não foi possível alcançar o servidor. Verifique endereço, porta e rede.'],
    [
      'CredentialsUnreadable',
      'A senha salva não pode ser lida. Edite a conexão e informe a senha.',
    ],
    ['TimedOut', 'A consulta passou de 30 segundos e foi interrompida.'],
    ['Failed', 'O banco não conseguiu executar a consulta: coluna não existe'],
  ])('explains the %s status and keeps the text', async (status, message) => {
    renderApp(
      '/conexoes/c1/consulta',
      api({
        execute: () =>
          ok({
            ...SUCCESS,
            status,
            message: status === 'Failed' ? 'coluna não existe' : null,
            columns: [],
            rows: [],
          }),
      }),
    );
    const user = userEvent.setup();
    await write(user, 'select x');

    await user.click(screen.getByRole('button', { name: 'Executar' }));

    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(screen.getByLabelText('Consulta SQL')).toHaveValue('select x');
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('says the connection no longer exists', async () => {
    renderApp(
      '/conexoes/c1/consulta',
      api({
        execute: () => problem(404, 'connection_not_found', 'A conexão não existe mais.'),
      }),
    );
    const user = userEvent.setup();
    await write(user);

    await user.click(screen.getByRole('button', { name: 'Executar' }));

    expect(await screen.findByText('A conexão não existe mais.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Voltar para as conexões' })).toBeInTheDocument();
  });

  it('is linked from every connection', async () => {
    renderApp(
      '/conexoes',
      api({ list: [CONNECTION, { ...CONNECTION, id: 'c2', name: 'Outro', port: 6432 }] }),
    );

    await waitFor(() =>
      expect(screen.getByRole('link', { name: 'Consultar Loja' })).toHaveAttribute(
        'href',
        '/conexoes/c1/consulta',
      ),
    );
    expect(screen.getByRole('link', { name: 'Consultar Outro' })).toHaveAttribute(
      'href',
      '/conexoes/c2/consulta',
    );
  });
});
