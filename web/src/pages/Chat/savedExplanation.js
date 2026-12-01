const MESSAGES = {
  Disabled: 'Explicação desligada.',
  NoRows: 'Nenhum resultado encontrado.',
  Unavailable: 'A explicação não pôde ser gerada.',
  Cancelled: 'Explicação cancelada.',
};

export function savedExplanation(exchange) {
  const { explanationStatus, explanation, rowsExplained, rowCount, resultTruncated } = exchange;
  if (explanationStatus === 'None') return null;
  if (explanationStatus !== 'Generated')
    return { status: explanationStatus, message: MESSAGES[explanationStatus] };

  const partial = rowsExplained < rowCount || resultTruncated;
  return {
    status: explanationStatus,
    text: explanation,
    partial,
    message: partial
      ? `A explicação considerou apenas as primeiras ${rowsExplained} linhas do resultado.`
      : null,
  };
}
