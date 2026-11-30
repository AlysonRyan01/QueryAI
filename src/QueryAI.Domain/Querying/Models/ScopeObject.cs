using QueryAI.Domain.Structures.Enums;

namespace QueryAI.Domain.Querying.Models;

public sealed record ScopeObject(
    string Schema,
    string Name,
    DatabaseObjectKind Kind,
    bool IsExcluded,
    IReadOnlyList<ScopeColumn> Columns)
{
    public string FullName => $"{Schema}.{Name}";

    public IEnumerable<ScopeColumn> AllowedColumns => Columns.Where(c => !c.IsExcluded);

    public bool HasExcludedColumns => Columns.Any(c => c.IsExcluded);
}
