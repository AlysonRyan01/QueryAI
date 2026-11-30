using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Structures.Entities;

namespace QueryAI.Domain.Querying.Models;

public sealed class ExecutionScope
{
    private readonly Dictionary<(string Schema, string Name), ScopeObject> _objects;

    private ExecutionScope(IEnumerable<ScopeObject> objects)
    {
        _objects = objects.ToDictionary(o => (o.Schema, o.Name));
    }

    public static Rejection? CheckStructure(DatabaseConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        if (connection.StructureReadAtUtc is null)
        {
            return Rejections.StructureNeverRead();
        }

        return connection.StructureOutdated ? Rejections.StructureOutdated() : null;
    }

    public static ExecutionScope From(IEnumerable<DatabaseObject> objects)
    {
        ArgumentNullException.ThrowIfNull(objects);

        return new ExecutionScope(objects.Select(o => new ScopeObject(
            o.SchemaName,
            o.Name,
            o.Kind,
            o.IsExcluded,
            o.Columns
                .OrderBy(c => c.Ordinal)
                .Select(c => new ScopeColumn(c.Name, c.DataType, c.Ordinal, o.IsExcluded || c.IsExcluded))
                .ToList())));
    }

    public IReadOnlyList<ScopeObject> Released => _objects.Values
        .Where(o => !o.IsExcluded && o.AllowedColumns.Any())
        .OrderBy(o => o.Schema, StringComparer.Ordinal)
        .ThenBy(o => o.Name, StringComparer.Ordinal)
        .ToList();

    public ScopeObject? Find(string schema, string name) => _objects.GetValueOrDefault((schema, name));
}
