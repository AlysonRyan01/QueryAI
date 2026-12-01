using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Conversations.Entities;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class InMemoryChatSettingsRepository : IChatSettingsRepository
{
    public ChatSettings? Settings { get; set; }

    public Task<ChatSettings?> GetAsync(CancellationToken cancellationToken) => Task.FromResult(Settings);

    public void Add(ChatSettings settings) => Settings = settings;
}
