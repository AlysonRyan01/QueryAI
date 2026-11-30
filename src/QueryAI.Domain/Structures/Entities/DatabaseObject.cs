using QueryAI.Domain.Common.Entities;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Domain.Structures.Entities;

public sealed class DatabaseObject : Entity
{
    public const int NameMaxLength = 128;

    private readonly List<DatabaseColumn> _columns = [];

    private DatabaseObject()
    {
        SchemaName = string.Empty;
        Name = string.Empty;
    }

    public Guid ConnectionId { get; private set; }

    public string SchemaName { get; private set; }

    public string Name { get; private set; }

    public DatabaseObjectKind Kind { get; private set; }

    public bool IsExcluded { get; private set; }

    public IReadOnlyList<DatabaseColumn> Columns => _columns;

    public static DatabaseObject Create(Guid connectionId, ObservedObject observed)
    {
        ArgumentNullException.ThrowIfNull(observed);
        ArgumentException.ThrowIfNullOrEmpty(observed.Schema);
        ArgumentException.ThrowIfNullOrEmpty(observed.Name);

        var databaseObject = new DatabaseObject
        {
            ConnectionId = connectionId,
            SchemaName = observed.Schema,
            Name = observed.Name,
            Kind = observed.Kind,
        };
        databaseObject._columns.AddRange(
            observed.Columns.Select(column => DatabaseColumn.Create(databaseObject.Id, column)));
        return databaseObject;
    }

    public bool SetExclusion(bool isExcluded)
    {
        if (IsExcluded == isExcluded)
        {
            return false;
        }

        IsExcluded = isExcluded;
        return true;
    }

    internal void ChangeKind(DatabaseObjectKind kind) => Kind = kind;

    internal void AddColumn(ObservedColumn observed) => _columns.Add(DatabaseColumn.Create(Id, observed));

    internal void RemoveColumn(DatabaseColumn column) => _columns.Remove(column);
}
