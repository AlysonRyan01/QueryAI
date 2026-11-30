using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Structures.Entities;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class InMemoryDatabaseStructureRepository : IDatabaseStructureRepository
{
    public List<DatabaseObject> Objects { get; } = [];

    public Task<IReadOnlyList<DatabaseObject>> ListAsync(Guid connectionId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DatabaseObject>>(Objects
            .Where(o => o.ConnectionId == connectionId)
            .OrderBy(o => o.SchemaName, StringComparer.Ordinal)
            .ThenBy(o => o.Name, StringComparer.Ordinal)
            .ToList());

    public Task<DatabaseObject?> GetObjectAsync(Guid connectionId, Guid objectId, CancellationToken cancellationToken) =>
        Task.FromResult(Objects.FirstOrDefault(o => o.ConnectionId == connectionId && o.Id == objectId));

    public Task<DatabaseObject?> GetObjectByColumnAsync(
        Guid connectionId, Guid columnId, CancellationToken cancellationToken) =>
        Task.FromResult(Objects.FirstOrDefault(
            o => o.ConnectionId == connectionId && o.Columns.Any(c => c.Id == columnId)));

    public void AddRange(IEnumerable<DatabaseObject> objects) => Objects.AddRange(objects);

    public void RemoveRange(IEnumerable<DatabaseObject> objects)
    {
        foreach (var databaseObject in objects.ToList())
        {
            Objects.Remove(databaseObject);
        }
    }
}
