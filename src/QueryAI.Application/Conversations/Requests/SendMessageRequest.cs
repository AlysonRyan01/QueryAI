namespace QueryAI.Application.Conversations.Requests;

public sealed record SendMessageRequest(string? Question, Guid? ModelId = null);
