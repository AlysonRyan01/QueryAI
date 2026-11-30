using QueryAI.Domain.Querying.Entities;
using QueryAI.Domain.Querying.Enums;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Application.Querying.Dtos;

public sealed record ExecutionResultDto(
    Guid RecordId,
    ExecutionStatus Status,
    RejectionDto? Rejection,
    string? Message,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<string?>> Rows,
    bool Truncated,
    long DurationMs,
    string? ExecutedStatement)
{
    public static ExecutionResultDto From(QueryRecord record, ExecutionResult result)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(result);
        return new ExecutionResultDto(
            record.Id,
            result.Status,
            result.Rejection is { } rejection ? RejectionDto.From(rejection) : null,
            result.Message,
            result.Columns,
            result.Rows,
            result.Truncated,
            (long)result.Duration.TotalMilliseconds,
            record.ExecutedStatement);
    }
}
