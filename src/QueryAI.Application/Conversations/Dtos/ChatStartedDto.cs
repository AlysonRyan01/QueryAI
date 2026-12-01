namespace QueryAI.Application.Conversations.Dtos;

public sealed record ChatStartedDto(Guid ConversationId, Guid ExchangeId, string Title);
