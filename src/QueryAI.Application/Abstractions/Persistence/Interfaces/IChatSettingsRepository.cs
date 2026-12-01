using QueryAI.Domain.Conversations.Entities;

namespace QueryAI.Application.Abstractions.Persistence.Interfaces;

public interface IChatSettingsRepository
{
    Task<ChatSettings?> GetAsync(CancellationToken cancellationToken);

    void Add(ChatSettings settings);
}
