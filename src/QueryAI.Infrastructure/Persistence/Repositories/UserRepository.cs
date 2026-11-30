using Microsoft.EntityFrameworkCore;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Users.Entities;
using QueryAI.Infrastructure.Persistence.Contexts;

namespace QueryAI.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

    public Task<User?> GetAccountAsync(CancellationToken cancellationToken) =>
        db.Users.FirstOrDefaultAsync(cancellationToken);

    public Task<bool> AccountExistsAsync(CancellationToken cancellationToken) =>
        db.Users.AnyAsync(cancellationToken);

    public void Add(User user) => db.Users.Add(user);

    public void Remove(User user) => db.Users.Remove(user);
}
