namespace QueryAI.Domain.Questions.Enums;

public enum QuestionFailureCode
{
    NotConfigured,
    NoModel,
    ModelNotListed,
    StructureNeverRead,
    StructureOutdated,
    NothingReleased,
    StructureTooLarge,
    PerMinute,
    PerDay,
    KeyRejected,
    NoCredits,
    ContentBlocked,
    ProviderRateLimited,
    ModelUnavailable,
    NoCompliantProvider,
    ProviderError,
    IncompleteAnswer,
    UnexpectedFormat,
}
