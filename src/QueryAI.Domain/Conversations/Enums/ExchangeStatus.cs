namespace QueryAI.Domain.Conversations.Enums;

public enum ExchangeStatus
{
    Pending,
    Completed,
    Rejected,
    ExecutionFailed,
    Unanswerable,
    OffTopic,
    Refused,
    LimitReached,
    ProviderFailed,
    InvalidResponse,
    TimedOut,
    Cancelled,
}
