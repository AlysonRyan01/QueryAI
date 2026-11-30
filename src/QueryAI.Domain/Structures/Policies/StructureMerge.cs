using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Domain.Structures.Policies;

public static class StructureMerge
{
    public static StructureMergeResult Apply(
        Guid connectionId,
        IReadOnlyList<DatabaseObject> current,
        IReadOnlyList<ObservedObject> observed)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(observed);

        var remaining = current.ToDictionary(o => (o.SchemaName, o.Name));
        var added = new List<DatabaseObject>();
        var discarded = new List<string>();
        var addedColumns = 0;
        var removedColumns = 0;

        foreach (var item in observed)
        {
            if (!remaining.Remove((item.Schema, item.Name), out var existing))
            {
                added.Add(DatabaseObject.Create(connectionId, item));
                continue;
            }

            existing.ChangeKind(item.Kind);
            var columns = existing.Columns.ToDictionary(c => c.Name, StringComparer.Ordinal);
            foreach (var column in item.Columns)
            {
                if (columns.Remove(column.Name, out var known))
                {
                    known.Refresh(column);
                }
                else
                {
                    existing.AddColumn(column);
                    addedColumns++;
                }
            }

            foreach (var gone in columns.Values.OrderBy(c => c.Ordinal))
            {
                if (gone.IsExcluded)
                {
                    discarded.Add($"{existing.SchemaName}.{existing.Name}.{gone.Name}");
                }

                existing.RemoveColumn(gone);
                removedColumns++;
            }
        }

        var removed = remaining.Values.ToList();
        foreach (var gone in removed)
        {
            if (gone.IsExcluded)
            {
                discarded.Add($"{gone.SchemaName}.{gone.Name}");
            }

            discarded.AddRange(gone.Columns
                .Where(c => c.IsExcluded)
                .Select(c => $"{gone.SchemaName}.{gone.Name}.{c.Name}"));
        }

        discarded.Sort(StringComparer.Ordinal);
        var summary = new StructureSummary(added.Count, removed.Count, addedColumns, removedColumns, discarded);
        return new StructureMergeResult(added, removed, summary);
    }
}
