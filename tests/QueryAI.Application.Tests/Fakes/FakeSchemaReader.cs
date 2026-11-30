using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Application.Abstractions.Databases.Models;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class FakeSchemaReader : ISchemaReader
{
    public DatabaseKind Kind => DatabaseKind.PostgreSql;

    public SchemaReadResult Result { get; set; } = SchemaReadResult.Success(
    [
        new ObservedObject("loja", "clientes", DatabaseObjectKind.Table,
            [new ObservedColumn("id", "integer", 1), new ObservedColumn("email", "text", 2)]),
        new ObservedObject("loja", "pedidos", DatabaseObjectKind.Table, [new ObservedColumn("id", "integer", 1)]),
    ]);

    public bool NeverAnswers { get; set; }

    public Action? WhileReading { get; set; }

    public List<(ConnectionAccess Access, string Password)> Calls { get; } = [];

    public Task<SchemaReadResult> ReadAsync(
        ConnectionAccess access, string password, CancellationToken cancellationToken)
    {
        Calls.Add((access, password));
        WhileReading?.Invoke();
        return NeverAnswers ? new TaskCompletionSource<SchemaReadResult>().Task : Task.FromResult(Result);
    }
}
