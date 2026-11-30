using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Application.Abstractions.Databases.Interfaces;

public interface IDatabaseProvider
{
    DatabaseKind Kind { get; }

    Task<ConnectionTestStatus> TestAsync(ConnectionAccess access, string password, CancellationToken cancellationToken);
}
