namespace QueryAI.Domain.Querying.Enums;

public enum ExecutionStatus
{
    Running,
    Succeeded,
    Rejected,
    Failed,
    TimedOut,
    Cancelled,
    CredentialsRejected,
    Unreachable,
    CredentialsUnreadable,
}
