const STRUCTURE_CODES = new Set([
  'structure_never_read',
  'structure_outdated',
  'nothing_released',
  'structure_too_large',
]);

const SETTINGS_CODES = new Set([
  'no_model',
  'model_not_listed',
  'model_unavailable',
  'no_compliant_provider',
]);

export function answerLink(code, connectionId) {
  if (STRUCTURE_CODES.has(code))
    return { to: `/conexoes/${connectionId}/estrutura`, label: 'Abrir a estrutura' };
  if (SETTINGS_CODES.has(code)) return { to: '/configuracoes', label: 'Abrir as configurações' };
  return null;
}

export const formatMoment = (value) =>
  new Date(value).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'medium' });
