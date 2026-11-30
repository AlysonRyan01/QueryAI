import { describe, expect, it } from 'vitest';
import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, renderApp } from '../../test/renderApp.jsx';

function api(rejection) {
  return (url) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/connections/c1') return ok({ id: 'c1', name: 'Loja', kind: 'PostgreSql' });
    if (url === '/api/connections/c1/structure')
      return ok({ readAtUtc: '2026-11-30T12:00:00Z', outdated: false, objects: [] });
    if (url === '/api/connections/c1/queries')
      return ok({
        recordId: 'r1',
        status: 'Rejected',
        rejection,
        message: rejection.message,
        columns: [],
        rows: [],
        truncated: false,
        durationMs: 1,
        executedStatement: null,
      });
    return undefined;
  };
}

async function run(rejection) {
  renderApp('/conexoes/c1/consulta', api(rejection));
  const user = userEvent.setup();
  await user.type(await screen.findByLabelText('Consulta SQL'), 'select x');
  await user.click(screen.getByRole('button', { name: 'Executar' }));
  await screen.findByText(rejection.message);
  expect(screen.getByLabelText('Consulta SQL')).toHaveValue('select x');
  expect(screen.queryByRole('table')).not.toBeInTheDocument();
}

describe('query refusals', () => {
  it.each([
    'item_blocked',
    'item_not_in_structure',
    'structure_never_read',
    'structure_outdated',
    'structure_changed',
  ])('links to the structure for %s', async (code) => {
    await run({ code, message: `Recusa ${code}`, item: 'loja.clientes' });

    expect(screen.getByRole('link', { name: 'Abrir a estrutura' })).toHaveAttribute(
      'href',
      '/conexoes/c1/estrutura',
    );
    expect(screen.getByText('Item: loja.clientes')).toBeInTheDocument();
  });

  it('explains how to fix a user able to write', async () => {
    await run({
      code: 'user_can_write',
      message: 'O usuário desta conexão pode alterar o banco.',
      item: 'superusuário',
    });

    expect(screen.getByText('Permissão encontrada: superusuário')).toBeInTheDocument();
    expect(
      screen.getByText(/Crie no banco um usuário apenas com permissão de leitura/),
    ).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Editar a conexão' })).toHaveAttribute(
      'href',
      '/conexoes/c1/editar',
    );
  });

  it.each([
    'invalid_syntax',
    'multiple_statements',
    'not_read_only',
    'unsupported_construct',
    'function_not_allowed',
    'schema_required',
    'internal_table',
  ])('shows the message of %s without extra links', async (code) => {
    await run({ code, message: `Recusa ${code}`, item: null });

    expect(screen.queryByRole('link', { name: 'Abrir a estrutura' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Editar a conexão' })).not.toBeInTheDocument();
    expect(screen.queryByText(/^Item:/)).not.toBeInTheDocument();
  });
});
