using QueryAI.Domain.Conversations.Enums;

namespace QueryAI.Application.Conversations.Dtos;

public sealed record ChatDoneDto(ExchangeStatus Status, int InputTokens, int OutputTokens, decimal Cost);
