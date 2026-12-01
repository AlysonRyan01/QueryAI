using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class FakeSqlValidator : ISqlValidator
{
    public DatabaseKind Kind => DatabaseKind.PostgreSql;

    public Rejection? Rejection { get; set; }

    public Func<string, Rejection?>? Rejects { get; set; }

    public List<(string Statement, ExecutionScope Scope)> Calls { get; } = [];

    public ValidationResult Validate(string statement, ExecutionScope scope)
    {
        Calls.Add((statement, scope));
        return (Rejects?.Invoke(statement) ?? Rejection) is { } rejection
            ? ValidationResult.Reject(rejection)
            : ValidationResult.Accept(new ValidatedStatement("REWRITTEN " + statement, []));
    }
}
