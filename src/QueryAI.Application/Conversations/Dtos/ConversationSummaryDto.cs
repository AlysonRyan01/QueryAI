namespace QueryAI.Application.Conversations.Dtos;

public sealed record ConversationSummaryDto(
    Guid Id,
    string Title,
    Guid ConnectionId,
    string ConnectionName,
    bool ConnectionExists,
    DateTimeOffset UpdatedAtUtc);
