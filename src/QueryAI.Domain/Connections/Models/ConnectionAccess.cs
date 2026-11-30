using QueryAI.Domain.Connections.Enums;

namespace QueryAI.Domain.Connections.Models;

public sealed record ConnectionAccess(
    DatabaseKind Kind,
    string Host,
    int Port,
    string Database,
    string Username,
    bool UseEncryption);
