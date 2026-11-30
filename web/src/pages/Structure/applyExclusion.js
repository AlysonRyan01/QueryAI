export function applyExclusion(structure, { type, id, isExcluded }) {
  const update = (item) => (item.id === id ? { ...item, isExcluded } : item);

  return {
    ...structure,
    objects: structure.objects.map((object) =>
      type === 'object' ? update(object) : { ...object, columns: object.columns.map(update) },
    ),
  };
}
