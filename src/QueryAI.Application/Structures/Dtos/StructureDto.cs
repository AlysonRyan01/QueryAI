using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Structures.Entities;

namespace QueryAI.Application.Structures.Dtos;

public sealed record StructureDto(
    DateTimeOffset? ReadAtUtc,
    bool Outdated,
    IReadOnlyList<StructureObjectDto> Objects)
{
    public static StructureDto From(DatabaseConnection connection, IEnumerable<DatabaseObject> objects)
    {
        ArgumentNullException.ThrowIfNull(connection);
        return new StructureDto(
            connection.StructureReadAtUtc,
            connection.StructureOutdated,
            objects.Select(StructureObjectDto.From).ToList());
    }
}
