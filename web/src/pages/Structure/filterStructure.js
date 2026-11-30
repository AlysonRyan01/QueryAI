const matches = (value, term) => value.toLocaleLowerCase('pt-BR').includes(term);

export function filterStructure(objects, search) {
  const term = search.trim().toLocaleLowerCase('pt-BR');
  if (!term) return objects.map((object) => ({ object, columns: object.columns, expand: false }));

  return objects.flatMap((object) => {
    if (matches(object.schema, term) || matches(object.name, term))
      return [{ object, columns: object.columns, expand: false }];

    const columns = object.columns.filter((column) => matches(column.name, term));
    return columns.length > 0 ? [{ object, columns, expand: true }] : [];
  });
}
