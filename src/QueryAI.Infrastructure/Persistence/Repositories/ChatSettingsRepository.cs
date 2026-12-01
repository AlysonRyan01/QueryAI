using Microsoft.EntityFrameworkCore;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Conversations.Entities;
using QueryAI.Infrastructure.Persistence.Contexts;

namespace QueryAI.Infrastructure.Persistence.Repositories;

internal sealed class ChatSettingsRepository(AppDbContext db) : IChatSettingsRepository
{
    public Task<ChatSettings?> GetAsync(CancellationToken cancellationToken) =>
        db.ChatSettings.FirstOrDefaultAsync(cancellationToken);

    public void Add(ChatSettings settings) => db.ChatSettings.Add(settings);
}
