using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Conversations.Entities;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class InMemoryConversationRepository : IConversationRepository
{
    public List<Conversation> Conversations { get; } = [];

    public List<ConversationExchange> Exchanges { get; } = [];

    public void Add(Conversation conversation) => Conversations.Add(conversation);

    public void AddExchange(ConversationExchange exchange) => Exchanges.Add(exchange);

    public Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Conversations.FirstOrDefault(c => c.Id == id));

    public Task<IReadOnlyList<ConversationExchange>> ListExchangesAsync(
        Guid conversationId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ConversationExchange>>(Exchanges
            .Where(e => e.ConversationId == conversationId)
            .OrderBy(e => e.CreatedAtUtc)
            .ThenBy(e => e.Id)
            .ToList());

    public Task<IReadOnlyList<Conversation>> ListRecentAsync(int count, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Conversation>>(Conversations
            .OrderByDescending(c => c.UpdatedAtUtc)
            .Take(count)
            .ToList());

    public void Remove(Conversation conversation)
    {
        Conversations.Remove(conversation);
        Exchanges.RemoveAll(e => e.ConversationId == conversation.Id);
    }
}
