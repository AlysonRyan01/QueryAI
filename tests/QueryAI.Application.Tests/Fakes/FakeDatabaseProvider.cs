using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class FakeDatabaseProvider(DatabaseKind kind) : IDatabaseProvider
{
    public DatabaseKind Kind => kind;

    public ConnectionTestStatus Status { get; set; } = ConnectionTestStatus.Succeeded;

    public bool NeverAnswers { get; set; }

    public List<(ConnectionAccess Access, string Password)> Calls { get; } = [];

    public Task<ConnectionTestStatus> TestAsync(
        ConnectionAccess access, string password, CancellationToken cancellationToken)
    {
        Calls.Add((access, password));
        return NeverAnswers ? new TaskCompletionSource<ConnectionTestStatus>().Task : Task.FromResult(Status);
    }
}
