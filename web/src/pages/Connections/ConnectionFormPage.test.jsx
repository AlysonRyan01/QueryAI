import { describe, expect, it } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, problem, renderApp } from '../../test/renderApp.jsx';

function api({ create, test } = {}) {
  return (url, init) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/connections/test') return test?.(JSON.parse(init.body));
    if (url === '/api/connections' && init.method === 'POST')
      return create?.(JSON.parse(init.body));
    if (url === '/api/connections') return ok([]);
    return undefined;
  };
}

async function fillForm(user) {
  await user.type(await screen.findByLabelText('Nome da conexão'), 'Vendas');
  await user.type(screen.getByLabelText('Endereço'), ' db.local ');
  await user.type(screen.getByLabelText('Banco de dados'), 'vendas');
  await user.type(screen.getByLabelText('Usuário do banco'), 'leitor');
  await user.type(screen.getByLabelText('Senha'), 'senha do banco');
}

describe('ConnectionFormPage', () => {
  it('starts with PostgreSQL defaults and the guidance texts', async () => {
    renderApp('/conexoes/nova', api());

    expect(await screen.findByLabelText('Porta')).toHaveValue('5432');
    expect(screen.getByLabelText('Conexão criptografada')).toBeChecked();
    expect(screen.getByText('O certificado do servidor não é verificado.')).toBeInTheDocument();
    expect(
      screen.getByText('Use um usuário com permissão somente de leitura.'),
    ).toBeInTheDocument();
  });

  it('suggests the port of the selected type without overriding a typed one', async () => {
    renderApp('/conexoes/nova', api());
    const user = userEvent.setup();
    const port = await screen.findByLabelText('Porta');

    await user.selectOptions(screen.getByLabelText('Tipo de banco'), 'SqlServer');
    expect(port).toHaveValue('1433');

    await user.clear(port);
    await user.type(port, '15000');
    await user.selectOptions(screen.getByLabelText('Tipo de banco'), 'PostgreSql');
    expect(port).toHaveValue('15000');
  });

  it.each([
    ['Succeeded', 'Conexão realizada com sucesso.'],
    ['CredentialsRejected', 'Usuário ou senha recusados pelo banco.'],
    [
      'Unreachable',
      'Não foi possível alcançar o servidor em até 15 segundos. Verifique endereço, porta e rede.',
    ],
    [
      'CredentialsUnreadable',
      'A senha salva não pode ser lida. Edite a conexão e informe a senha.',
    ],
    [
      'Failed',
      'Não foi possível conectar. Revise o nome do banco e a opção "Conexão criptografada".',
    ],
  ])('shows the message for the %s test result', async (status, message) => {
    let sent;
    renderApp(
      '/conexoes/nova',
      api({
        test: (body) => {
          sent = body;
          return ok({ status });
        },
      }),
    );
    const user = userEvent.setup();
    await fillForm(user);

    await user.click(screen.getByRole('button', { name: 'Testar conexão' }));

    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(sent).toEqual({
      kind: 'PostgreSql',
      host: 'db.local',
      port: 5432,
      database: 'vendas',
      username: 'leitor',
      password: 'senha do banco',
      useEncryption: true,
    });
  });

  it('discards the test result when the data changes', async () => {
    renderApp('/conexoes/nova', api({ test: () => ok({ status: 'Succeeded' }) }));
    const user = userEvent.setup();
    await fillForm(user);
    await user.click(screen.getByRole('button', { name: 'Testar conexão' }));
    await screen.findByText('Conexão realizada com sucesso.');

    await user.type(screen.getByLabelText('Endereço'), 'x');

    expect(screen.queryByText('Conexão realizada com sucesso.')).not.toBeInTheDocument();
  });

  it('saves without testing and returns to the list', async () => {
    let sent;
    const { router, fetchMock } = renderApp(
      '/conexoes/nova',
      api({
        create: (body) => {
          sent = body;
          return ok({ id: 'c1', ...body });
        },
      }),
    );
    const user = userEvent.setup();
    await fillForm(user);

    await user.click(screen.getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/conexoes'));
    expect(sent).toMatchObject({ name: 'Vendas', description: null, host: 'db.local' });
    expect(fetchMock).not.toHaveBeenCalledWith('/api/connections/test', expect.anything());
  });

  it('validates the fields before calling the server', async () => {
    const { fetchMock } = renderApp('/conexoes/nova', api());
    const user = userEvent.setup();
    await user.type(await screen.findByLabelText('Endereço'), 'a,b');

    await user.click(screen.getByRole('button', { name: 'Salvar' }));

    expect(screen.getByText('O nome deve ter entre 2 e 80 caracteres.')).toBeInTheDocument();
    expect(screen.getByText('Informe um endereço válido.')).toBeInTheDocument();
    expect(screen.getByText('Informe o nome do banco.')).toBeInTheDocument();
    expect(screen.getByText('Informe o usuário do banco.')).toBeInTheDocument();
    expect(screen.getByText('Informe a senha.')).toBeInTheDocument();
    expect(fetchMock).not.toHaveBeenCalledWith(
      '/api/connections',
      expect.objectContaining({ method: 'POST' }),
    );
  });

  it('shows a repeated name on the name field', async () => {
    renderApp(
      '/conexoes/nova',
      api({
        create: () => problem(409, 'connection_name_taken', 'Já existe uma conexão com esse nome.'),
      }),
    );
    const user = userEvent.setup();
    await fillForm(user);

    await user.click(screen.getByRole('button', { name: 'Salvar' }));

    await waitFor(() =>
      expect(screen.getByLabelText('Nome da conexão')).toHaveAttribute('aria-invalid', 'true'),
    );
    expect(screen.getAllByText('Já existe uma conexão com esse nome.').length).toBeGreaterThan(0);
  });

  it('shows field errors returned by the server', async () => {
    renderApp(
      '/conexoes/nova',
      api({
        create: () =>
          problem(400, 'validation_failed', 'Os dados informados são inválidos.', {
            errors: { port: ['A porta deve estar entre 1 e 65535.'] },
          }),
      }),
    );
    const user = userEvent.setup();
    await fillForm(user);

    await user.click(screen.getByRole('button', { name: 'Salvar' }));

    expect(await screen.findByText('A porta deve estar entre 1 e 65535.')).toBeInTheDocument();
    expect(screen.getByText('Revise os campos destacados.')).toBeInTheDocument();
  });
});
