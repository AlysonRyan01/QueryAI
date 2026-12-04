import { describe, expect, it } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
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

  it('sends a signed-in user from account creation to the home page', async () => {
    const { router } = renderApp('/primeiro-acesso', state({ me: ACCOUNT }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/'));
  });

  it('shows the layout with all areas for the signed-in account', async () => {
    renderApp('/', state({ me: ACCOUNT }));

    const nav = await screen.findByRole('navigation', { name: 'Navegação principal' });
    for (const label of ['Início', 'Conexões', 'Chat', 'Configurações']) {
      expect(nav).toHaveTextContent(label);
    }
    expect(nav).not.toHaveTextContent('Histórico');
    expect(screen.getByText('Suas consultas recentes aparecerão aqui')).toBeInTheDocument();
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
