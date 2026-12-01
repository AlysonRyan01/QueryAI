using QueryAI.Domain.Conversations.Enums;

namespace QueryAI.Application.Conversations.Dtos;

public sealed record ChatExplanationDto(
    ExplanationStatus Status, string? Text, int? RowsExplained, bool Partial, string? Message);
