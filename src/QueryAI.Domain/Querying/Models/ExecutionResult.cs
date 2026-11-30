using QueryAI.Domain.Querying.Enums;

namespace QueryAI.Domain.Querying.Models;

public sealed record ExecutionResult(
    ExecutionStatus Status,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<string?>> Rows,
    bool Truncated,
    TimeSpan Duration,
    Rejection? Rejection = null,
    string? Message = null)
{
    public static ExecutionResult Succeeded(
        IReadOnlyList<string> columns,
        IReadOnlyList<IReadOnlyList<string?>> rows,
        bool truncated,
        TimeSpan duration) =>
        new(ExecutionStatus.Succeeded, columns, rows, truncated, duration);

    public static ExecutionResult Rejected(Rejection rejection, TimeSpan duration) =>
        new(ExecutionStatus.Rejected, [], [], Truncated: false, duration, rejection, rejection?.Message);

    public static ExecutionResult Unsuccessful(ExecutionStatus status, TimeSpan duration, string? message = null) =>
        new(status, [], [], Truncated: false, duration, Message: message);
}
