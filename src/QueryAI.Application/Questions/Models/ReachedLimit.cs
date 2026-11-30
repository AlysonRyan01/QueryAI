using QueryAI.Domain.Questions.Enums;

namespace QueryAI.Application.Questions.Models;

public sealed record ReachedLimit(QuestionFailureCode Code, DateTimeOffset RetryAtUtc);
