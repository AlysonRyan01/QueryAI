namespace QueryAI.Application.Conversations.Requests;

public sealed record StartConversationRequest(Guid ConnectionId, string? Question, Guid? ModelId = null);
