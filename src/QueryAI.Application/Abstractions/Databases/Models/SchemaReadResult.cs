using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Application.Abstractions.Databases.Models;

public sealed record SchemaReadResult(StructureReadStatus Status, IReadOnlyList<ObservedObject> Objects)
{
    public static SchemaReadResult Success(IReadOnlyList<ObservedObject> objects) =>
        new(StructureReadStatus.Succeeded, objects);

    public static SchemaReadResult Failure(StructureReadStatus status) => new(status, []);
}
