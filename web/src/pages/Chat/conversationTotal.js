export function conversationTotal(saved, live) {
  const answers = live.map((exchange) => exchange.done).filter(Boolean);
  const parts = saved ? [saved, ...answers] : answers;
  const sum = (field) => parts.reduce((total, part) => total + part[field], 0);
  return {
    inputTokens: sum('inputTokens'),
    outputTokens: sum('outputTokens'),
    cost: sum('cost'),
  };
}
