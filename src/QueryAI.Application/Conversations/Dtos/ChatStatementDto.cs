using QueryAI.Domain.Questions.Enums;

namespace QueryAI.Application.Conversations.Dtos;

public sealed record ChatStatementDto(
    QuestionStatus Status,
    string? Code,
    string? Message,
    string? Sql,
    Guid QuestionId,
    string? Model,
    DateTimeOffset? RetryAtUtc);
