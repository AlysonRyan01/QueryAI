using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Users.Entities;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class InMemoryUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Id == id));

    public Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        Task.FromResult(Users.FirstOrDefault(u => u.NormalizedEmail == normalizedEmail));

    public Task<User?> GetAccountAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Users.FirstOrDefault());

    public Task<bool> AccountExistsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Users.Count > 0);

    public void Add(User user) => Users.Add(user);

    public void Remove(User user) => Users.Remove(user);
}
