using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Connections.Entities;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class InMemoryDatabaseConnectionRepository : IDatabaseConnectionRepository
{
    public List<DatabaseConnection> Connections { get; } = [];

    public Task<DatabaseConnection?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Connections.FirstOrDefault(c => c.Id == id));

    public Task<IReadOnlyList<DatabaseConnection>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DatabaseConnection>>(
            Connections.OrderBy(c => c.NormalizedName, StringComparer.Ordinal).ToList());

    public Task<bool> NameExistsAsync(string normalizedName, Guid? exceptId, CancellationToken cancellationToken) =>
        Task.FromResult(Connections.Any(c => c.NormalizedName == normalizedName && c.Id != exceptId));

    public Task<bool> ReloadAsync(DatabaseConnection connection, CancellationToken cancellationToken) =>
        Task.FromResult(Connections.Contains(connection));

    public void Add(DatabaseConnection connection) => Connections.Add(connection);

    public void Remove(DatabaseConnection connection) => Connections.Remove(connection);
}
