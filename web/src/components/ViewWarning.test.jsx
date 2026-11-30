import { describe, expect, it } from 'vitest';
import { render, screen } from '@testing-library/react';
import { ACCOUNT, ok, renderApp } from '../test/renderApp.jsx';
import ViewWarning from './ViewWarning.jsx';

const object = (name, kind, isExcluded = false, columnExcluded = false) => ({
  id: name,
  schema: 'loja',
  name,
  kind,
  isExcluded,
  columns: [{ id: `${name}-c`, name: 'id', dataType: 'integer', isExcluded: columnExcluded }],
});

const WARNING = /Visões liberadas podem expor itens bloqueados/;

describe('ViewWarning', () => {
  it('lists allowed views when a table is blocked', () => {
    render(
      <ViewWarning
        objects={[
          object('clientes', 'Table', true),
          object('resumo', 'View'),
          object('oculta', 'View', true),
        ]}
      />,
    );

    expect(screen.getByText(WARNING)).toBeInTheDocument();
    expect(screen.getByText('loja.resumo')).toBeInTheDocument();
    expect(screen.queryByText('loja.oculta')).not.toBeInTheDocument();
  });

  it('also warns when only a column is blocked', () => {
    render(
      <ViewWarning
        objects={[object('clientes', 'Table', false, true), object('resumo', 'View')]}
      />,
    );

    expect(screen.getByText(WARNING)).toBeInTheDocument();
  });

  it.each([
    [[object('clientes', 'Table'), object('resumo', 'View')]],
    [[object('clientes', 'Table', true)]],
    [[object('resumo', 'View', true)]],
    [[]],
  ])('stays silent without a block and an allowed view (%#)', (objects) => {
    const { container } = render(<ViewWarning objects={objects} />);

    expect(container).toBeEmptyDOMElement();
  });

  it.each(['/conexoes/c1/consulta', '/conexoes/c1/estrutura'])('appears on %s', async (path) => {
    renderApp(path, (url) => {
      if (url === '/api/auth/me') return ok(ACCOUNT);
      if (url === '/api/connections/c1') return ok({ id: 'c1', name: 'Loja', kind: 'PostgreSql' });
      if (url === '/api/connections/c1/structure')
        return ok({
          readAtUtc: '2026-11-30T12:00:00Z',
          outdated: false,
          objects: [object('clientes', 'Table', true), object('resumo', 'View')],
        });
      return undefined;
    });

    expect(await screen.findByText(WARNING)).toBeInTheDocument();
  });
});
