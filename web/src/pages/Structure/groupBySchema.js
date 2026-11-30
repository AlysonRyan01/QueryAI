export function groupBySchema(objects) {
  const groups = new Map();
  for (const object of objects) {
    if (!groups.has(object.schema)) groups.set(object.schema, []);
    groups.get(object.schema).push(object);
  }
  return [...groups];
}
