using QueryAI.Domain.AiModels.Entities;

namespace QueryAI.Application.Abstractions.Persistence.Interfaces;

public interface IAiModelRepository
{
    Task<IReadOnlyList<AiModel>> ListAsync(CancellationToken cancellationToken);

    void Add(AiModel model);

    void Remove(AiModel model);
}
