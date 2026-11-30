using Microsoft.EntityFrameworkCore;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Structures.Entities;
using QueryAI.Infrastructure.Persistence.Contexts;

namespace QueryAI.Infrastructure.Persistence.Repositories;

internal sealed class DatabaseStructureRepository(AppDbContext db) : IDatabaseStructureRepository
{
    public async Task<IReadOnlyList<DatabaseObject>> ListAsync(Guid connectionId, CancellationToken cancellationToken) =>
        await db.DatabaseObjects
            .Include(o => o.Columns)
            .Where(o => o.ConnectionId == connectionId)
            .OrderBy(o => o.SchemaName)
            .ThenBy(o => o.Name)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public Task<DatabaseObject?> GetObjectAsync(Guid connectionId, Guid objectId, CancellationToken cancellationToken) =>
        db.DatabaseObjects.FirstOrDefaultAsync(
            o => o.ConnectionId == connectionId && o.Id == objectId, cancellationToken);

    public Task<DatabaseObject?> GetObjectByColumnAsync(
        Guid connectionId, Guid columnId, CancellationToken cancellationToken) =>
        db.DatabaseObjects
            .Include(o => o.Columns.Where(c => c.Id == columnId))
            .FirstOrDefaultAsync(
                o => o.ConnectionId == connectionId && o.Columns.Any(c => c.Id == columnId), cancellationToken);

    public void AddRange(IEnumerable<DatabaseObject> objects) => db.DatabaseObjects.AddRange(objects);

    public void RemoveRange(IEnumerable<DatabaseObject> objects) => db.DatabaseObjects.RemoveRange(objects);
}
