using QueryAI.Domain.Connections.Entities;

namespace QueryAI.Application.Abstractions.Persistence.Interfaces;

public interface IDatabaseConnectionRepository
{
    Task<DatabaseConnection?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<DatabaseConnection>> ListAsync(CancellationToken cancellationToken);

    Task<bool> NameExistsAsync(string normalizedName, Guid? exceptId, CancellationToken cancellationToken);

    Task<bool> ReloadAsync(DatabaseConnection connection, CancellationToken cancellationToken);

    void Add(DatabaseConnection connection);

    void Remove(DatabaseConnection connection);
}
