using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Abstractions.Ai.Exceptions;

public sealed class AiProviderException : Exception
{
    public AiProviderException()
    {
    }

    public AiProviderException(string message)
        : base(message)
    {
    }

    public AiProviderException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public AiProviderException(
        QuestionStatus status,
        QuestionFailureCode? failureCode,
        QuestionUsage? usage = null,
        TimeSpan? retryAfter = null)
        : base("The AI provider call failed.")
    {
        Status = status;
        FailureCode = failureCode;
        Usage = usage ?? QuestionUsage.None;
        RetryAfter = retryAfter;
    }

    public QuestionStatus Status { get; } = QuestionStatus.ProviderFailed;

    public QuestionFailureCode? FailureCode { get; } = QuestionFailureCode.ProviderError;

    public QuestionUsage Usage { get; } = QuestionUsage.None;

    public TimeSpan? RetryAfter { get; }
}
