using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Querying.Enums;
using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Domain.Tests.Querying;

public sealed class ExecutionScopeTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static DatabaseConnection Connection() =>
        DatabaseConnection.Create(
            "Loja",
            null,
            new ConnectionAccess(DatabaseKind.PostgreSql, "db", 5432, "loja", "leitor", false),
            Now);

    private static DatabaseObject Clientes() =>
        DatabaseObject.Create(
            Guid.NewGuid(),
            new ObservedObject("loja", "clientes", DatabaseObjectKind.Table,
                [new ObservedColumn("email", "text", 2), new ObservedColumn("id", "integer", 1)]));

    [Fact]
    public void A_structure_never_read_is_refused() =>
        ExecutionScope.CheckStructure(Connection())!.Code.ShouldBe(RejectionCode.StructureNeverRead);

    [Fact]
    public void An_outdated_structure_is_refused()
    {
        var connection = Connection();
        connection.MarkStructureRead(Now);
        connection.Update("Loja", null, connection.Access with { Port = 5433 }, Now);

        ExecutionScope.CheckStructure(connection)!.Code.ShouldBe(RejectionCode.StructureOutdated);
    }

    [Fact]
    public void A_current_structure_is_accepted()
    {
        var connection = Connection();
        connection.MarkStructureRead(Now);

        ExecutionScope.CheckStructure(connection).ShouldBeNull();
    }

    [Fact]
    public void Columns_keep_their_order_and_their_own_blocks()
    {
        var clientes = Clientes();
        clientes.Columns.Single(c => c.Name == "email").SetExclusion(true);

        var found = ExecutionScope.From([clientes]).Find("loja", "clientes")!;

        found.Columns.Select(c => c.Name).ShouldBe(["id", "email"]);
        found.AllowedColumns.Select(c => c.Name).ShouldBe(["id"]);
        found.HasExcludedColumns.ShouldBeTrue();
        found.IsExcluded.ShouldBeFalse();
        found.FullName.ShouldBe("loja.clientes");
    }

    [Fact]
    public void Every_column_of_a_blocked_object_is_blocked()
    {
        var clientes = Clientes();
        clientes.SetExclusion(true);

        var found = ExecutionScope.From([clientes]).Find("loja", "clientes")!;

        found.IsExcluded.ShouldBeTrue();
        found.AllowedColumns.ShouldBeEmpty();
    }

    [Fact]
    public void Names_are_matched_exactly()
    {
        var scope = ExecutionScope.From([Clientes()]);

        scope.Find("loja", "Clientes").ShouldBeNull();
        scope.Find("Loja", "clientes").ShouldBeNull();
        scope.Find("public", "clientes").ShouldBeNull();
    }
}
