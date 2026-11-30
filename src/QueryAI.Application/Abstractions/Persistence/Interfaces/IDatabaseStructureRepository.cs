using QueryAI.Domain.Structures.Entities;

namespace QueryAI.Application.Abstractions.Persistence.Interfaces;

public interface IDatabaseStructureRepository
{
    Task<IReadOnlyList<DatabaseObject>> ListAsync(Guid connectionId, CancellationToken cancellationToken);

    Task<DatabaseObject?> GetObjectAsync(Guid connectionId, Guid objectId, CancellationToken cancellationToken);

    Task<DatabaseObject?> GetObjectByColumnAsync(Guid connectionId, Guid columnId, CancellationToken cancellationToken);

    void AddRange(IEnumerable<DatabaseObject> objects);

    void RemoveRange(IEnumerable<DatabaseObject> objects);
}
