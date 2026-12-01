using QueryAI.Domain.Conversations.Entities;

namespace QueryAI.Application.Abstractions.Persistence.Interfaces;

public interface IConversationRepository
{
    void Add(Conversation conversation);

    void AddExchange(ConversationExchange exchange);

    Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ConversationExchange>> ListExchangesAsync(
        Guid conversationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Conversation>> ListRecentAsync(int count, CancellationToken cancellationToken);

    void Remove(Conversation conversation);
}
