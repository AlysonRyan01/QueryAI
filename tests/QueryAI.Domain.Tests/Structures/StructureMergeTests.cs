using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;
using QueryAI.Domain.Structures.Policies;

namespace QueryAI.Domain.Tests.Structures;

public sealed class StructureMergeTests
{
    private static readonly Guid ConnectionId = Guid.NewGuid();

    private static ObservedObject Observed(string name, params string[] columns) =>
        new("loja", name, DatabaseObjectKind.Table,
            columns.Select((column, index) => new ObservedColumn(column, "text", index + 1)).ToList());

    private static List<DatabaseObject> Existing(params ObservedObject[] observed) =>
        observed.Select(o => DatabaseObject.Create(ConnectionId, o)).ToList();

    [Fact]
    public void An_empty_copy_receives_everything_allowed()
    {
        var result = StructureMerge.Apply(ConnectionId, [], [Observed("clientes", "id", "email")]);

        var added = result.ObjectsToAdd.ShouldHaveSingleItem();
        added.ConnectionId.ShouldBe(ConnectionId);
        added.IsExcluded.ShouldBeFalse();
        added.Columns.Select(c => c.Name).ShouldBe(["id", "email"]);
        result.ObjectsToRemove.ShouldBeEmpty();
        result.Summary.AddedObjects.ShouldBe(1);
        result.Summary.AddedColumns.ShouldBe(0);
    }

    [Fact]
    public void Existing_items_keep_id_and_exclusion_and_receive_new_details()
    {
        var current = Existing(Observed("clientes", "id", "email"));
        var clientes = current[0];
        var email = clientes.Columns.Single(c => c.Name == "email");
        clientes.SetExclusion(true);
        email.SetExclusion(true);
        var observed = new ObservedObject("loja", "clientes", DatabaseObjectKind.View,
            [new ObservedColumn("email", "character varying(80)", 1), new ObservedColumn("id", "integer", 2)]);

        var result = StructureMerge.Apply(ConnectionId, current, [observed]);

        result.ObjectsToAdd.ShouldBeEmpty();
        result.ObjectsToRemove.ShouldBeEmpty();
        clientes.Kind.ShouldBe(DatabaseObjectKind.View);
        clientes.IsExcluded.ShouldBeTrue();
        var kept = clientes.Columns.Single(c => c.Name == "email");
        kept.Id.ShouldBe(email.Id);
        kept.IsExcluded.ShouldBeTrue();
        kept.DataType.ShouldBe("character varying(80)");
        kept.Ordinal.ShouldBe(1);
        result.Summary.ShouldSatisfyAllConditions(
            s => s.AddedObjects.ShouldBe(0),
            s => s.RemovedObjects.ShouldBe(0),
            s => s.DiscardedExclusions.ShouldBeEmpty());
    }

    [Fact]
    public void New_and_missing_columns_are_counted()
    {
        var current = Existing(Observed("clientes", "id", "email"));
        current[0].Columns.Single(c => c.Name == "email").SetExclusion(true);

        var result = StructureMerge.Apply(ConnectionId, current, [Observed("clientes", "id", "contato")]);

        current[0].Columns.Select(c => c.Name).ShouldBe(["id", "contato"], ignoreOrder: true);
        current[0].Columns.Single(c => c.Name == "contato").IsExcluded.ShouldBeFalse();
        result.Summary.AddedColumns.ShouldBe(1);
        result.Summary.RemovedColumns.ShouldBe(1);
        result.Summary.DiscardedExclusions.ShouldBe(["loja.clientes.email"]);
    }

    [Fact]
    public void Removed_objects_report_their_discarded_exclusions()
    {
        var current = Existing(Observed("pagamentos", "id", "valor"), Observed("clientes", "id"));
        current[0].SetExclusion(true);
        current[0].Columns.Single(c => c.Name == "valor").SetExclusion(true);

        var result = StructureMerge.Apply(ConnectionId, current, [Observed("clientes", "id")]);

        result.ObjectsToRemove.ShouldHaveSingleItem().Name.ShouldBe("pagamentos");
        result.Summary.RemovedObjects.ShouldBe(1);
        result.Summary.RemovedColumns.ShouldBe(0);
        result.Summary.DiscardedExclusions.ShouldBe(["loja.pagamentos", "loja.pagamentos.valor"]);
    }

    [Fact]
    public void Names_are_compared_exactly()
    {
        var current = Existing(Observed("Clientes", "id"));
        current[0].SetExclusion(true);

        var result = StructureMerge.Apply(ConnectionId, current, [Observed("clientes", "id")]);

        result.ObjectsToAdd.ShouldHaveSingleItem().IsExcluded.ShouldBeFalse();
        result.ObjectsToRemove.ShouldHaveSingleItem();
        result.Summary.DiscardedExclusions.ShouldBe(["loja.Clientes"]);
    }

    [Fact]
    public void Objects_with_the_same_name_in_different_schemas_are_distinct()
    {
        var current = Existing(Observed("clientes", "id"));
        var other = Observed("clientes", "id") with { Schema = "rh" };

        var result = StructureMerge.Apply(ConnectionId, current, [Observed("clientes", "id"), other]);

        result.ObjectsToAdd.ShouldHaveSingleItem().SchemaName.ShouldBe("rh");
        result.ObjectsToRemove.ShouldBeEmpty();
    }
}
