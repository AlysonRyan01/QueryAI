using QueryAI.Domain.Structures.Entities;

namespace QueryAI.Domain.Structures.Models;

public sealed record StructureMergeResult(
    IReadOnlyList<DatabaseObject> ObjectsToAdd,
    IReadOnlyList<DatabaseObject> ObjectsToRemove,
    StructureSummary Summary);
