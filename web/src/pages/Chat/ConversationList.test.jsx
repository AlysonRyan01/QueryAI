import { describe, expect, it } from 'vitest';
import { act, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { renderApp } from '../../test/renderApp.jsx';
import { chatApi, STARTED, STATEMENT, RESULT, EXPLANATION, DONE } from './chatTestApi.js';
import { savedApi } from './savedTestApi.js';

function open(path = '/chat', options) {
  const saved = savedApi(options);
  const api = chatApi({ extra: saved.handler });
  const utils = renderApp(path, api.handler);
  return { ...utils, ...api, saved, user: userEvent.setup() };
}

const list = () => screen.findByRole('navigation', { name: 'Conversas' });

describe('conversation list', () => {
  it('shows title, connection and date, newest first', async () => {
    open();

    const links = await within(await list()).findAllByRole('link');
    expect(links.map((link) => link.getAttribute('href'))).toEqual(['/chat/v9', '/chat/v8']);
    expect(links[0]).toHaveTextContent('Clientes por estado');
    expect(links[0]).toHaveTextContent('Loja');
    expect(links[0]).toHaveTextContent('30/11/2026');
  });

  it('says when there is no conversation yet', async () => {
    open('/chat', { conversations: [] });

    expect(await screen.findByText('Nenhuma conversa ainda.')).toBeInTheDocument();
  });

  it('opens a conversation and continues it', async () => {
    const { user, calls, router } = open();

    await user.click(await screen.findByRole('link', { name: /Clientes por estado/ }));

    expect(await screen.findByText('São Paulo lidera.')).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/chat/v9');
    expect(screen.queryByLabelText('Conexão')).not.toBeInTheDocument();
    expect(screen.getByText('Conexão: Loja')).toBeInTheDocument();
    await user.type(screen.getByLabelText('Mensagem'), 'e o Rio?');
    await user.click(screen.getByRole('button', { name: 'Enviar' }));
    await waitFor(() => expect(calls[0]?.url).toBe('/api/conversations/v9/messages'));
    expect(screen.getByText('São Paulo lidera.')).toBeInTheDocument();
  });

  it('starts a new conversation', async () => {
    const { user, router } = open('/chat/v9');
    await screen.findByText('São Paulo lidera.');

    await user.click(screen.getByRole('button', { name: 'Nova conversa' }));

    await waitFor(() => expect(router.state.location.pathname).toBe('/chat'));
    expect(screen.queryByText('São Paulo lidera.')).not.toBeInTheDocument();
    expect(await screen.findByLabelText('Conexão')).toBeInTheDocument();
  });

  it('refreshes the list when a conversation starts', async () => {
    const { user, stream, saved } = open();
    await user.type(await screen.findByLabelText('Mensagem'), 'oi');
    await user.click(screen.getByRole('button', { name: 'Enviar' }));
    const before = saved.listCalls();

    await act(async () => {
      stream().send(STARTED, STATEMENT, RESULT, EXPLANATION, DONE);
      stream().close();
    });

    await waitFor(() => expect(saved.listCalls()).toBeGreaterThan(before));
    expect(screen.getByText('São 42 no total.')).toBeInTheDocument();
  });

  it('cancels the answer when another conversation is opened', async () => {
    const { user, calls, stream } = open();
    await user.type(await screen.findByLabelText('Mensagem'), 'oi');
    await user.click(screen.getByRole('button', { name: 'Enviar' }));
    await act(async () => stream().send(STARTED));

    await user.click(screen.getByRole('link', { name: /Clientes por estado/ }));

    await screen.findByText('São Paulo lidera.');
    expect(calls[0].signal.aborted).toBe(true);
  });

  it('cancels an unsent first answer when a new conversation is requested', async () => {
    const { user, calls } = open();
    await user.type(await screen.findByLabelText('Mensagem'), 'oi');
    await user.click(screen.getByRole('button', { name: 'Enviar' }));

    await user.click(screen.getByRole('button', { name: 'Nova conversa' }));

    await waitFor(() => expect(calls[0].signal.aborted).toBe(true));
    expect(screen.queryByText('Pensando...')).not.toBeInTheDocument();
  });

  it('deletes after confirmation and leaves the deleted conversation', async () => {
    const { user, saved, router } = open('/chat/v9');
    await screen.findByText('São Paulo lidera.');

    await user.click(await screen.findByRole('button', { name: 'Apagar Clientes por estado' }));
    const dialog = await screen.findByRole('dialog');
    expect(saved.deleted).toEqual([]);
    await user.click(within(dialog).getByRole('button', { name: 'Apagar' }));

    await waitFor(() => expect(saved.deleted).toEqual(['v9']));
    await waitFor(() => expect(router.state.location.pathname).toBe('/chat'));
    await waitFor(() =>
      expect(screen.queryByRole('link', { name: /Clientes por estado/ })).not.toBeInTheDocument(),
    );
  });

  it('keeps the conversation when the deletion is cancelled', async () => {
    const { user, saved } = open('/chat/v9');
    await user.click(await screen.findByRole('button', { name: 'Apagar Clientes por estado' }));

    await user.click(
      within(await screen.findByRole('dialog')).getByRole('button', { name: 'Cancelar' }),
    );

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(saved.deleted).toEqual([]);
  });

  it('explains an unknown conversation', async () => {
    open('/chat/nada');

    expect(await screen.findByText('Conversa não encontrada')).toBeInTheDocument();
  });

  it('reads a saved conversation even without a model', async () => {
    const saved = savedApi();
    const api = chatApi({
      settings: { configured: false, dataCollectionAllowed: false, models: [], limits: {} },
      extra: saved.handler,
    });
    renderApp('/chat/v9', api.handler);

    expect(await screen.findByText('São Paulo lidera.')).toBeInTheDocument();
    expect(screen.getByText(/QUERYAI_OPENROUTER_API_KEY/)).toBeInTheDocument();
    expect(screen.queryByLabelText('Mensagem')).not.toBeInTheDocument();
  });
});
