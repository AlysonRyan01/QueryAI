using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class FakeSqlExecutor : ISqlExecutor
{
    public DatabaseKind Kind => DatabaseKind.PostgreSql;

    public ExecutionResult Result { get; set; } =
        ExecutionResult.Succeeded(["id"], [["1"], [null]], truncated: false, TimeSpan.FromMilliseconds(12));

    public bool NeverAnswers { get; set; }

    public Exception? Failure { get; set; }

    public Action? WhileExecuting { get; set; }

    public List<(ConnectionAccess Access, string Password, ValidatedStatement Statement)> Calls { get; } = [];

    public async Task<ExecutionResult> ExecuteAsync(
        ConnectionAccess access,
        string password,
        ValidatedStatement statement,
        CancellationToken cancellationToken)
    {
        Calls.Add((access, password, statement));
        WhileExecuting?.Invoke();
        if (NeverAnswers)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        return Failure is null ? Result : throw Failure;
    }
}
