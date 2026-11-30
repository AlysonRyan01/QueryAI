using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.AiModels.Entities;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class InMemoryAiModelRepository : IAiModelRepository
{
    public List<AiModel> Models { get; } = [];

    public Task<IReadOnlyList<AiModel>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AiModel>>(Models.OrderBy(m => m.CreatedAtUtc).ToList());

    public void Add(AiModel model) => Models.Add(model);

    public void Remove(AiModel model) => Models.Remove(model);
}
