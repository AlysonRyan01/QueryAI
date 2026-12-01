namespace QueryAI.Application.Conversations.Dtos;

public sealed record ConversationDto(
    Guid Id,
    string Title,
    Guid ConnectionId,
    string ConnectionName,
    bool ConnectionExists,
    IReadOnlyList<ExchangeDto> Exchanges,
    int InputTokens,
    int OutputTokens,
    decimal Cost);
