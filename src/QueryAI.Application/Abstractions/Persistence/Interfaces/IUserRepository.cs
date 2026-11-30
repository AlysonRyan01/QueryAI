using QueryAI.Domain.Users.Entities;

namespace QueryAI.Application.Abstractions.Persistence.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task<User?> GetAccountAsync(CancellationToken cancellationToken);

    Task<bool> AccountExistsAsync(CancellationToken cancellationToken);

    void Add(User user);

    void Remove(User user);
}
