using Microsoft.EntityFrameworkCore;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Conversations.Entities;
using QueryAI.Infrastructure.Persistence.Contexts;

namespace QueryAI.Infrastructure.Persistence.Repositories;

internal sealed class ConversationRepository(AppDbContext db) : IConversationRepository
{
    public void Add(Conversation conversation) => db.Conversations.Add(conversation);

    public void AddExchange(ConversationExchange exchange) => db.ConversationExchanges.Add(exchange);

    public Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Conversations.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ConversationExchange>> ListExchangesAsync(
        Guid conversationId, CancellationToken cancellationToken) =>
        await db.ConversationExchanges
            .AsNoTracking()
            .Where(e => e.ConversationId == conversationId)
            .OrderBy(e => e.CreatedAtUtc)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Conversation>> ListRecentAsync(int count, CancellationToken cancellationToken) =>
        await db.Conversations
            .AsNoTracking()
            .OrderByDescending(c => c.UpdatedAtUtc)
            .ThenByDescending(c => c.Id)
            .Take(count)
            .ToListAsync(cancellationToken);

    public void Remove(Conversation conversation) => db.Conversations.Remove(conversation);
}
