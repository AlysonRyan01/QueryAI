using QueryAI.Domain.Common.Entities;
using QueryAI.Domain.Querying.Enums;

namespace QueryAI.Domain.Querying.Entities;

public sealed class QueryRecord : Entity
{
    public const int ConnectionNameMaxLength = 80;
    public const int StatementMaxLength = 20_000;

    private QueryRecord()
    {
        ConnectionName = string.Empty;
        Statement = string.Empty;
    }

    public Guid ConnectionId { get; private set; }

    public string ConnectionName { get; private set; }

    public Guid? UserId { get; private set; }

    public Guid? QuestionId { get; private set; }

    public string Statement { get; private set; }

    public string? ExecutedStatement { get; private set; }

    public ExecutionStatus Status { get; private set; }

    public RejectionCode? RejectionCode { get; private set; }

    public string? Message { get; private set; }

    public int? RowCount { get; private set; }

    public bool Truncated { get; private set; }

    public long? DurationMs { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static QueryRecord Start(
        Guid connectionId,
        string connectionName,
        Guid? userId,
        string statement,
        string? executedStatement,
        DateTimeOffset now,
        Guid? questionId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionName);
        ArgumentException.ThrowIfNullOrEmpty(statement);
        if (connectionName.Length > ConnectionNameMaxLength)
        {
            throw new ArgumentException("Connection name is too long.", nameof(connectionName));
        }

        if (statement.Length > StatementMaxLength)
        {
            throw new ArgumentException("Statement is too long.", nameof(statement));
        }

        return new QueryRecord
        {
            ConnectionId = connectionId,
            ConnectionName = connectionName,
            UserId = userId,
            QuestionId = questionId,
            Statement = statement.Replace('\0', '\uFFFD'),
            ExecutedStatement = executedStatement,
            Status = ExecutionStatus.Running,
            CreatedAtUtc = now,
        };
    }

    public void Complete(
        ExecutionStatus status,
        TimeSpan duration,
        RejectionCode? rejectionCode = null,
        string? message = null,
        int? rowCount = null,
        bool truncated = false)
    {
        if (Status != ExecutionStatus.Running)
        {
            throw new InvalidOperationException("The record is already complete.");
        }

        if (status == ExecutionStatus.Running)
        {
            throw new ArgumentException("A record cannot be completed as running.", nameof(status));
        }

        if ((status == ExecutionStatus.Rejected) != rejectionCode.HasValue)
        {
            throw new ArgumentException("Only rejected records carry a rejection code.", nameof(rejectionCode));
        }

        if (status is not (ExecutionStatus.Succeeded or ExecutionStatus.Failed or ExecutionStatus.TimedOut
            or ExecutionStatus.Cancelled))
        {
            ExecutedStatement = null;
        }

        Status = status;
        DurationMs = (long)duration.TotalMilliseconds;
        RejectionCode = rejectionCode;
        Message = status == ExecutionStatus.Rejected ? message : null;
        RowCount = status == ExecutionStatus.Succeeded ? rowCount : null;
        Truncated = truncated;
    }
}
