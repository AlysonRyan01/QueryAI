namespace QueryAI.Domain.Questions.Enums;

public enum QuestionStatus
{
    Running,
    Answered,
    Unanswerable,
    Refused,
    LimitReached,
    ProviderFailed,
    InvalidResponse,
    TimedOut,
    Cancelled,
}
