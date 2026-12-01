using QueryAI.Domain.Conversations.Enums;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Conversations.Models;

public sealed record ExplanationResult(
    ExplanationStatus Status,
    string? Text,
    int? RowsExplained,
    bool Partial,
    string? Message,
    QuestionUsage Usage);
