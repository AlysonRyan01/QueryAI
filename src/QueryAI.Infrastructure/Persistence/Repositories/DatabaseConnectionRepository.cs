using Microsoft.EntityFrameworkCore;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Infrastructure.Persistence.Contexts;

namespace QueryAI.Infrastructure.Persistence.Repositories;

internal sealed class DatabaseConnectionRepository(AppDbContext db) : IDatabaseConnectionRepository
{
    public Task<DatabaseConnection?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.DatabaseConnections.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<DatabaseConnection>> ListAsync(CancellationToken cancellationToken) =>
        await db.DatabaseConnections.AsNoTracking().OrderBy(c => c.NormalizedName).ToListAsync(cancellationToken);

    public Task<bool> NameExistsAsync(string normalizedName, Guid? exceptId, CancellationToken cancellationToken) =>
        db.DatabaseConnections.AnyAsync(
            c => c.NormalizedName == normalizedName && (exceptId == null || c.Id != exceptId), cancellationToken);

    public async Task<bool> ReloadAsync(DatabaseConnection connection, CancellationToken cancellationToken)
    {
        var entry = db.Entry(connection);
        await entry.ReloadAsync(cancellationToken);
        return entry.State != EntityState.Detached;
    }

    public void Add(DatabaseConnection connection) => db.DatabaseConnections.Add(connection);

    public void Remove(DatabaseConnection connection) => db.DatabaseConnections.Remove(connection);
}
