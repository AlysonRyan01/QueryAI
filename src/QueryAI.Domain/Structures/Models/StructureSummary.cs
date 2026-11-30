namespace QueryAI.Domain.Structures.Models;

public sealed record StructureSummary(
    int AddedObjects,
    int RemovedObjects,
    int AddedColumns,
    int RemovedColumns,
    IReadOnlyList<string> DiscardedExclusions);
