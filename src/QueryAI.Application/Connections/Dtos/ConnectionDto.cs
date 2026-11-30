using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;

namespace QueryAI.Application.Connections.Dtos;

public sealed record ConnectionDto(
    Guid Id,
    string Name,
    string? Description,
    DatabaseKind Kind,
    string Host,
    int Port,
    string Database,
    string Username,
    bool UseEncryption,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc)
{
    public static ConnectionDto From(DatabaseConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        return new ConnectionDto(
            connection.Id,
            connection.Name,
            connection.Description,
            connection.Kind,
            connection.Host,
            connection.Port,
            connection.DatabaseName,
            connection.Username,
            connection.UseEncryption,
            connection.CreatedAtUtc,
            connection.UpdatedAtUtc);
    }
}
