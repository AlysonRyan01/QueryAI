using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Application.Connections.Requests;

public class ConnectionAccessRequest
{
    public DatabaseKind? Kind { get; init; }

    public string? Host { get; init; }

    public int? Port { get; init; }

    public string? Database { get; init; }

    public string? Username { get; init; }

    public string? Password { get; init; }

    public bool? UseEncryption { get; init; }

    internal ConnectionAccess ToValidatedAccess() =>
        new(Kind!.Value, Host!, Port!.Value, Database!, Username!, UseEncryption!.Value);
}
