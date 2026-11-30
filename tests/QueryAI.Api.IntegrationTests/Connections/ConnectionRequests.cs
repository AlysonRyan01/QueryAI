using QueryAI.Domain.Connections.Models;

namespace QueryAI.Api.IntegrationTests.Connections;

internal static class ConnectionRequests
{
    public static object Draft(ConnectionAccess access, string? password) => new
    {
        access.Kind,
        access.Host,
        access.Port,
        access.Database,
        access.Username,
        Password = password,
        access.UseEncryption,
    };

    public static object Save(string name, ConnectionAccess access, string? password, string? description = null) => new
    {
        Name = name,
        Description = description,
        access.Kind,
        access.Host,
        access.Port,
        access.Database,
        access.Username,
        Password = password,
        access.UseEncryption,
    };
}
