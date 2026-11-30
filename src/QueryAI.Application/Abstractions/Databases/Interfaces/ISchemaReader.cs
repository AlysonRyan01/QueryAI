using QueryAI.Application.Abstractions.Databases.Models;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Application.Abstractions.Databases.Interfaces;

public interface ISchemaReader
{
    DatabaseKind Kind { get; }

    Task<SchemaReadResult> ReadAsync(ConnectionAccess access, string password, CancellationToken cancellationToken);
}
