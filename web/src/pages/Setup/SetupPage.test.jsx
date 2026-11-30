import { describe, expect, it } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, problem, renderApp } from '../../test/renderApp.jsx';

const PASSWORD = 'uma-senha-segura-1';

function freshInstance(onCreate) {
  return (url, init) => {
    if (url === '/api/auth/me') return problem(401, 'unauthorized');
    if (url === '/api/setup/status') return ok({ accountExists: false });
    if (url === '/api/setup/account' && init.method === 'POST')
      return onCreate(JSON.parse(init.body));
    return undefined;
  };
}

async function fillForm({
  name = 'Ana Souza',
  email = 'ana@queryai.test',
  password = PASSWORD,
  confirmation = PASSWORD,
} = {}) {
  const user = userEvent.setup();
  await user.type(await screen.findByLabelText('Nome'), name);
  await user.type(screen.getByLabelText('E-mail'), email);
  if (password) await user.type(screen.getByLabelText('Senha'), password);
  await user.type(screen.getByLabelText('Confirmar senha'), confirmation);
  await user.click(screen.getByRole('button', { name: 'Criar conta e entrar' }));
}

describe('SetupPage', () => {
  it('creates the account and goes to the home page signed in', async () => {
    let sent;
    const { router } = renderApp(
      '/primeiro-acesso',
      freshInstance((body) => {
        sent = body;
        return new Response(JSON.stringify(ACCOUNT), {
          status: 201,
          headers: { 'content-type': 'application/json' },
        });
      }),
    );

    await fillForm();

    await waitFor(() => expect(router.state.location.pathname).toBe('/'));
    expect(sent).toEqual({
      name: 'Ana Souza',
      email: 'ana@queryai.test',
      password: PASSWORD,
      passwordConfirmation: PASSWORD,
    });
    expect(await screen.findByRole('heading', { name: 'Olá, Ana' })).toBeInTheDocument();
  });

  it('accepts a short password', async () => {
    let sent;
    renderApp(
      '/primeiro-acesso',
      freshInstance((body) => {
        sent = body;
        return ok(ACCOUNT);
      }),
    );

    await fillForm({ password: 'abc', confirmation: 'abc' });

    await waitFor(() => expect(sent?.password).toBe('abc'));
  });

  it('validates before sending', async () => {
    const { fetchMock } = renderApp(
      '/primeiro-acesso',
      freshInstance(() => ok(ACCOUNT)),
    );

    await fillForm({ password: '', confirmation: 'outra' });

    expect(await screen.findByText('Informe a senha.')).toBeInTheDocument();
    expect(screen.getByText('A confirmação deve ser igual à senha.')).toBeInTheDocument();
    expect(fetchMock.mock.calls.some(([url]) => String(url) === '/api/setup/account')).toBe(false);
  });

  it('goes to login when the account was created in the meantime', async () => {
    const { router } = renderApp(
      '/primeiro-acesso',
      freshInstance(() => problem(409, 'account_already_exists')),
    );

    await fillForm();

    await waitFor(() => expect(router.state.location.pathname).toBe('/login'));
  });

  it('shows server field errors', async () => {
    renderApp(
      '/primeiro-acesso',
      freshInstance(() =>
        problem(400, 'validation_failed', 'Os dados informados são inválidos.', {
          errors: { email: ['Informe um e-mail válido.'] },
        }),
      ),
    );

    await fillForm();

    expect(await screen.findByText('Informe um e-mail válido.')).toBeInTheDocument();
    expect(screen.getByText('Revise os campos destacados.')).toBeInTheDocument();
  });
});
