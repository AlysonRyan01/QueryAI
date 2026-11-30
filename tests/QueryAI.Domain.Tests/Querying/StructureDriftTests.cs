using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Querying.Policies;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Domain.Tests.Querying;

public sealed class StructureDriftTests
{
    private static readonly ScopeObject Clientes = new(
        "loja", "clientes", DatabaseObjectKind.Table, false,
        [new ScopeColumn("id", "integer", 1, false), new ScopeColumn("email", "text", 2, true)]);

    private static ObservedObject Observed(DatabaseObjectKind kind, params (string Name, string Type)[] columns) =>
        new("loja", "clientes", kind, columns.Select((c, i) => new ObservedColumn(c.Name, c.Type, i + 1)).ToList());

    [Fact]
    public void The_same_structure_has_no_difference()
    {
        var observed = Observed(DatabaseObjectKind.Table, ("email", "text"), ("id", "integer"));

        StructureDrift.FindChanged([Clientes], [observed]).ShouldBeNull();
    }

    [Theory]
    [InlineData("id:integer")]
    [InlineData("id:integer,email:text,telefone:text")]
    [InlineData("id:integer,contato:text")]
    [InlineData("id:bigint,email:text")]
    [InlineData("id:integer,Email:text")]
    public void Column_changes_are_detected(string columns)
    {
        var observed = Observed(
            DatabaseObjectKind.Table,
            columns.Split(',').Select(c => (c.Split(':')[0], c.Split(':')[1])).ToArray());

        StructureDrift.FindChanged([Clientes], [observed]).ShouldBe("loja.clientes");
    }

    [Fact]
    public void A_kind_change_is_detected()
    {
        var observed = Observed(DatabaseObjectKind.View, ("id", "integer"), ("email", "text"));

        StructureDrift.FindChanged([Clientes], [observed]).ShouldBe("loja.clientes");
    }

    [Fact]
    public void A_missing_object_is_detected() =>
        StructureDrift.FindChanged([Clientes], []).ShouldBe("loja.clientes");

    [Fact]
    public void Nothing_referenced_means_nothing_changed() =>
        StructureDrift.FindChanged([], []).ShouldBeNull();
}
