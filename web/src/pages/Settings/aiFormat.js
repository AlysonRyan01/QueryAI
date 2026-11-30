const price = new Intl.NumberFormat('pt-BR', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 4,
});

const count = new Intl.NumberFormat('pt-BR');

const credits = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 10 });

export const consumptionText = ({ inputTokens, outputTokens, cost }) =>
  `${count.format(inputTokens + outputTokens)} tokens · ${credits.format(cost)} créditos`;

export const questionCountText = (questions) =>
  `${count.format(questions)} ${questions === 1 ? 'pergunta' : 'perguntas'}`;

export function priceText({ inputPricePerMillion, outputPricePerMillion }) {
  if (inputPricePerMillion == null || outputPricePerMillion == null)
    return 'Preço variável ou não informado';
  return `Entrada US$ ${price.format(inputPricePerMillion)} · saída US$ ${price.format(outputPricePerMillion)} por milhão de tokens`;
}
