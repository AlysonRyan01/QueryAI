namespace QueryAI.Application.Conversations.Models;

public sealed class ChatReply(IAsyncEnumerable<ChatEvent> events)
{
    public IAsyncEnumerable<ChatEvent> Events { get; } = events;
}
