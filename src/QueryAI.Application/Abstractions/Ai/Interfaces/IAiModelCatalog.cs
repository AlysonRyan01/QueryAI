using QueryAI.Application.Abstractions.Ai.Models;

namespace QueryAI.Application.Abstractions.Ai.Interfaces;

public interface IAiModelCatalog
{
    Task<IReadOnlyList<AiCatalogModel>> ListAsync(CancellationToken cancellationToken);
}
