import { describe, expect, it } from 'vitest';
import { screen } from '@testing-library/react';
import { ACCOUNT, ok, problem, renderApp } from '../../test/renderApp.jsx';

const SETTINGS = {
  configured: true,
  dataCollectionAllowed: false,
  models: [],
  limits: { perMinute: 10, perDay: 200 },
};

function open(usage) {
  renderApp('/configuracoes', (url) => {
    if (url === '/api/auth/me') return ok(ACCOUNT);
    if (url === '/api/ai') return ok(SETTINGS);
    if (url === '/api/ai/usage') return usage();
    return undefined;
  });
}

describe('AI usage', () => {
  it('shows the totals of the day and the month and the limits', async () => {
    open(() =>
      ok({
        today: { questions: 1, inputTokens: 1200, outputTokens: 30, cost: 0 },
        month: { questions: 12, inputTokens: 34000, outputTokens: 900, cost: 0.012345 },
      }),
    );

    expect(await screen.findByRole('heading', { name: 'Uso' })).toBeInTheDocument();
    expect(await screen.findByText('1 pergunta · 1.230 tokens · 0 créditos')).toBeInTheDocument();
    expect(
      screen.getByText('12 perguntas · 34.900 tokens · 0,012345 créditos'),
    ).toBeInTheDocument();
    expect(
      screen.getByText('Limites: 10 perguntas por minuto e 200 por dia. Dias e meses em UTC.'),
    ).toBeInTheDocument();
  });

  it('shows a failure to load', async () => {
    open(() => problem(500, 'internal_error', 'Falha no uso'));

    expect(await screen.findByText('Falha no uso', {}, { timeout: 8000 })).toBeInTheDocument();
  }, 10000);
});
