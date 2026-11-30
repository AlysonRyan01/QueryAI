using QueryAI.Domain.Common.Entities;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Domain.Structures.Entities;

public sealed class DatabaseColumn : Entity
{
    public const int NameMaxLength = 128;

    private DatabaseColumn()
    {
        Name = string.Empty;
        DataType = string.Empty;
    }

    public Guid ObjectId { get; private set; }

    public string Name { get; private set; }

    public string DataType { get; private set; }

    public int Ordinal { get; private set; }

    public bool IsExcluded { get; private set; }

    internal static DatabaseColumn Create(Guid objectId, ObservedColumn observed)
    {
        var column = new DatabaseColumn { ObjectId = objectId, Name = observed.Name };
        column.Refresh(observed);
        return column;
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

    internal void Refresh(ObservedColumn observed)
    {
        DataType = observed.DataType;
        Ordinal = observed.Ordinal;
    }
}
