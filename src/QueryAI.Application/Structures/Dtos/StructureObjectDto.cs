using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Structures.Enums;

namespace QueryAI.Application.Structures.Dtos;

public sealed record StructureObjectDto(
    Guid Id,
    string Schema,
    string Name,
    DatabaseObjectKind Kind,
    bool IsExcluded,
    IReadOnlyList<StructureColumnDto> Columns)
{
    public static StructureObjectDto From(DatabaseObject databaseObject)
    {
        ArgumentNullException.ThrowIfNull(databaseObject);
        return new StructureObjectDto(
            databaseObject.Id,
            databaseObject.SchemaName,
            databaseObject.Name,
            databaseObject.Kind,
            databaseObject.IsExcluded,
            databaseObject.Columns.OrderBy(c => c.Ordinal).Select(StructureColumnDto.From).ToList());
    }
}
