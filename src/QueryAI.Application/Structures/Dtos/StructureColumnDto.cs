using QueryAI.Domain.Structures.Entities;

namespace QueryAI.Application.Structures.Dtos;

public sealed record StructureColumnDto(Guid Id, string Name, string DataType, bool IsExcluded)
{
    public static StructureColumnDto From(DatabaseColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        return new StructureColumnDto(column.Id, column.Name, column.DataType, column.IsExcluded);
    }
}
