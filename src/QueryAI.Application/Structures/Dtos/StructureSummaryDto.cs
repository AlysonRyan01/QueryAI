using QueryAI.Domain.Structures.Models;

namespace QueryAI.Application.Structures.Dtos;

public sealed record StructureSummaryDto(
    int AddedObjects,
    int RemovedObjects,
    int AddedColumns,
    int RemovedColumns,
    IReadOnlyList<string> DiscardedExclusions)
{
    public static StructureSummaryDto From(StructureSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        return new StructureSummaryDto(
            summary.AddedObjects,
            summary.RemovedObjects,
            summary.AddedColumns,
            summary.RemovedColumns,
            summary.DiscardedExclusions);
    }
}
