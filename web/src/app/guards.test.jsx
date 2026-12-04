import { describe, expect, it } from 'vitest';
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, problem, renderApp } from '../test/renderApp.jsx';

const state =
  ({ me = null, accountExists = true } = {}) =>
  (url) => {
    if (url === '/api/auth/me') return me ? ok(me) : problem(401, 'unauthorized');
    if (url === '/api/setup/status') return ok({ accountExists });
    if (url === '/api/connections') return ok([]);
    return undefined;
  };

describe('route guards', () => {
  it('sends everyone to the account creation page while no account exists', async () => {
    const { router } = renderApp('/historico', state({ accountExists: false }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/primeiro-acesso'));
    expect(await screen.findByRole('heading', { name: 'Criar conta' })).toBeInTheDocument();
  });

  it('redirects /login to account creation while no account exists', async () => {
    const { router } = renderApp('/login', state({ accountExists: false }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/primeiro-acesso'));
  });

  it('redirects anonymous visitors to /login keeping the target once the account exists', async () => {
    const { router } = renderApp('/historico', state());

    await waitFor(() => expect(router.state.location.pathname).toBe('/login'));
    expect(router.state.location.search).toBe('?redirect=%2Fhistorico');
  });

  it('never shows account creation once the account exists', async () => {
    const { router } = renderApp('/primeiro-acesso', state());

    await waitFor(() => expect(router.state.location.pathname).toBe('/login'));
  });

  it('sends a signed-in user from account creation to the chat', async () => {
    const { router } = renderApp('/primeiro-acesso', state({ me: ACCOUNT }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/chat'));
  });

  it('opens the chat from the main address without keeping it in the history', async () => {
    const { router } = renderApp('/', state({ me: ACCOUNT }));

    expect(await screen.findByRole('heading', { name: 'Chat' })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/chat');
    expect(router.state.historyAction).toBe('REPLACE');
  });

  it('goes to the chat from the not found page', async () => {
    const { router } = renderApp('/nao-existe', state({ me: ACCOUNT }));

    await userEvent.setup().click(await screen.findByRole('link', { name: 'Voltar ao início' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/chat'));
  });

  it('shows the areas in order with the chat selected for the signed-in account', async () => {
    renderApp('/', state({ me: ACCOUNT }));

    const nav = await screen.findByRole('navigation', { name: 'Navegação principal' });
    await waitFor(() =>
      expect(within(nav).getByRole('link', { name: 'Chat' })).toHaveAttribute(
        'aria-current',
        'page',
      ),
    );
    expect(
      within(nav)
        .getAllByRole('link')
        .map((link) => link.textContent),
    ).toEqual(['Chat', 'Conexões', 'Configurações']);
  });

  it('shows the account details in Configurações', async () => {
    renderApp('/configuracoes', state({ me: ACCOUNT }));

    expect(await screen.findByRole('heading', { name: 'Conta' })).toBeInTheDocument();
    expect(screen.getByText(ACCOUNT.email)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Trocar senha/ })).toHaveAttribute(
      'href',
      '/trocar-senha',
    );
  });

  it.each(['/conexoes', '/chat'])('renders an empty state for %s', async (path) => {
    renderApp(path, state({ me: ACCOUNT }));

    expect(await screen.findByRole('heading', { level: 2 })).toBeInTheDocument();
  });

  it('treats the removed history address as not found', async () => {
    renderApp('/historico', state({ me: ACCOUNT }));

    expect(await screen.findByText('Página não encontrada')).toBeInTheDocument();
  });

  it('renders not found for unknown routes', async () => {
    renderApp('/nao-existe', state({ me: ACCOUNT }));

    expect(await screen.findByText('Página não encontrada')).toBeInTheDocument();
  });
});
