using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Domain.Querying.Policies;

public static class StructureDrift
{
    public static string? FindChanged(
        IReadOnlyList<ScopeObject> referenced, IReadOnlyList<ObservedObject> observed)
    {
        ArgumentNullException.ThrowIfNull(referenced);
        ArgumentNullException.ThrowIfNull(observed);

        var current = observed.ToDictionary(o => (o.Schema, o.Name));
        foreach (var expected in referenced)
        {
            if (!current.TryGetValue((expected.Schema, expected.Name), out var found)
                || found.Kind != expected.Kind
                || !SameColumns(expected, found))
            {
                return expected.FullName;
            }
        }

        return null;
    }

    private static bool SameColumns(ScopeObject expected, ObservedObject found) =>
        expected.Columns.Count == found.Columns.Count
        && expected.Columns
            .Select(c => (c.Name, c.DataType))
            .ToHashSet()
            .SetEquals(found.Columns.Select(c => (c.Name, c.DataType)));
}
