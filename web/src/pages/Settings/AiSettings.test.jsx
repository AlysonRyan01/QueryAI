import { describe, expect, it } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ACCOUNT, ok, problem, renderApp } from '../../test/renderApp.jsx';

const model = (id, name, isDefault = false, structuredOutput = true) => ({
  id,
  modelId: `acme/${id}`,
  name,
  isDefault,
  structuredOutput,
});

const CATALOG = [
  {
    modelId: 'acme/novo',
    name: 'Novo',
    inputPricePerMillion: 0.5,
    outputPricePerMillion: 2,
    structuredOutput: false,
  },
  {
    modelId: 'acme/um',
    name: 'Um',
    inputPricePerMillion: null,
    outputPricePerMillion: null,
    structuredOutput: true,
  },
];

function api({ configured = true, dataCollectionAllowed = false, addError } = {}) {
  let models = [model('um', 'Um', true), model('dois', 'Dois', false, false)];
  const calls = [];
  const settings = () => ({
    configured,
    dataCollectionAllowed,
    models,
    limits: { perMinute: 10, perDay: 200 },
  });
  const handler = (url, init) => {
    const method = init.method ?? 'GET';
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/ai') return ok(settings());
    if (url.startsWith('/api/ai/') && url !== '/api/ai/usage') calls.push(`${method} ${url}`);
    if (url.startsWith('/api/ai/catalog')) return ok(CATALOG);
    if (url === '/api/ai/models' && method === 'POST') {
      if (addError) return problem(422, addError, `Erro ${addError}`);
      const { modelId } = JSON.parse(init.body);
      models = [...models, { ...model('novo', 'Novo', false, false), modelId }];
      return ok(models.at(-1));
    }
    if (url === '/api/ai/models/dois/default') {
      models = models.map((m) => ({ ...m, isDefault: m.id === 'dois' }));
      return new Response(null, { status: 204 });
    }
    if (url === '/api/ai/models/dois' && method === 'DELETE') {
      models = models.filter((m) => m.id !== 'dois');
      return new Response(null, { status: 204 });
    }
    return undefined;
  };
  return { handler, calls };
}

function open(options) {
  const { handler, calls } = api(options);
  renderApp('/configuracoes', handler);
  return { calls, user: userEvent.setup() };
}

describe('AI settings', () => {
  it('lists the models with the default and the format notice', async () => {
    open();

    expect(await screen.findByRole('heading', { name: 'Inteligência artificial' })).toBeVisible();
    expect(await screen.findByText('Chave do provedor configurada.')).toBeInTheDocument();
    const items = screen.getAllByRole('listitem').filter((li) => li.textContent.includes('acme/'));
    expect(items[0]).toHaveTextContent('Padrão');
    expect(items[0]).not.toHaveTextContent('sem formato garantido');
    expect(items[1]).toHaveTextContent('sem formato garantido');
    expect(screen.queryByRole('button', { name: 'Tornar padrão Um' })).not.toBeInTheDocument();
    expect(screen.queryByText(/A coleta de dados está permitida/)).not.toBeInTheDocument();
  });

  it('warns when data collection is allowed', async () => {
    open({ dataCollectionAllowed: true });

    expect(await screen.findByText(/A coleta de dados está permitida/)).toBeInTheDocument();
  });

  it('changes the default and removes a model', async () => {
    const { user, calls } = open();

    await user.click(await screen.findByRole('button', { name: 'Tornar padrão Dois' }));
    await screen.findByRole('button', { name: 'Tornar padrão Um' });
    await user.click(screen.getByRole('button', { name: 'Remover Dois' }));

    await waitFor(() => expect(screen.queryByText('acme/dois')).not.toBeInTheDocument());
    expect(calls).toEqual(['PUT /api/ai/models/dois/default', 'DELETE /api/ai/models/dois']);
  });

  it('searches the catalog and adds a model', async () => {
    const { user, calls } = open();

    await user.type(await screen.findByLabelText('Buscar modelo'), 'no vo&');
    await user.click(screen.getByRole('button', { name: 'Buscar' }));

    expect(
      await screen.findByText('Entrada US$ 0,50 · saída US$ 2,00 por milhão de tokens'),
    ).toBeInTheDocument();
    expect(screen.getByText('Preço variável ou não informado')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Adicionar Um' })).toBeDisabled();
    expect(calls[0]).toBe('GET /api/ai/catalog?search=no%20vo%26');

    await user.click(screen.getByRole('button', { name: 'Adicionar Novo' }));

    await waitFor(() =>
      expect(screen.getByRole('button', { name: 'Adicionar Novo' })).toBeDisabled(),
    );
    expect(await screen.findByRole('button', { name: 'Remover Novo' })).toBeInTheDocument();
  });

  it('shows why a model was refused', async () => {
    const { user } = open({ addError: 'model_not_compatible' });
    await user.click(await screen.findByRole('button', { name: 'Buscar' }));

    await user.click(await screen.findByRole('button', { name: 'Adicionar Novo' }));

    expect(await screen.findByText('Erro model_not_compatible')).toBeInTheDocument();
  });

  it('explains a missing key without offering the search', async () => {
    open({ configured: false });

    expect(await screen.findByText(/QUERYAI_OPENROUTER_API_KEY/)).toBeInTheDocument();
    expect(screen.queryByLabelText('Buscar modelo')).not.toBeInTheDocument();
  });
});
