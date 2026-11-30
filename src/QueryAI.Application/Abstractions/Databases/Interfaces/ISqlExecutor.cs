using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Application.Abstractions.Databases.Interfaces;

public interface ISqlExecutor
{
    DatabaseKind Kind { get; }

    Task<ExecutionResult> ExecuteAsync(
        ConnectionAccess access,
        string password,
        ValidatedStatement statement,
        CancellationToken cancellationToken);
}
