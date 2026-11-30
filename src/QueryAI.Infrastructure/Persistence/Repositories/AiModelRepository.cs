using Microsoft.EntityFrameworkCore;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.AiModels.Entities;
using QueryAI.Infrastructure.Persistence.Contexts;

namespace QueryAI.Infrastructure.Persistence.Repositories;

internal sealed class AiModelRepository(AppDbContext db) : IAiModelRepository
{
    public async Task<IReadOnlyList<AiModel>> ListAsync(CancellationToken cancellationToken) =>
        await db.AiModels.OrderBy(m => m.CreatedAtUtc).ThenBy(m => m.Id).ToListAsync(cancellationToken);

    public void Add(AiModel model) => db.AiModels.Add(model);

    public void Remove(AiModel model) => db.AiModels.Remove(model);
}
