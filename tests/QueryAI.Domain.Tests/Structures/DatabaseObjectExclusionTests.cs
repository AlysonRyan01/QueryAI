using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Domain.Tests.Structures;

public sealed class DatabaseObjectExclusionTests
{
    private static DatabaseObject NewObject() =>
        DatabaseObject.Create(
            Guid.NewGuid(),
            new ObservedObject("loja", "clientes", DatabaseObjectKind.Table, [new ObservedColumn("email", "text", 1)]));

    [Fact]
    public void New_items_start_allowed()
    {
        var databaseObject = NewObject();

        databaseObject.IsExcluded.ShouldBeFalse();
        var column = databaseObject.Columns.ShouldHaveSingleItem();
        column.IsExcluded.ShouldBeFalse();
        column.ObjectId.ShouldBe(databaseObject.Id);
    }

    [Fact]
    public void SetExclusion_reports_only_real_changes()
    {
        var databaseObject = NewObject();

        databaseObject.SetExclusion(true).ShouldBeTrue();
        databaseObject.SetExclusion(true).ShouldBeFalse();
        databaseObject.SetExclusion(false).ShouldBeTrue();
    }

    [Fact]
    public void Object_and_column_marks_are_independent()
    {
        var databaseObject = NewObject();
        var column = databaseObject.Columns[0];

        column.SetExclusion(true);
        databaseObject.SetExclusion(true);
        databaseObject.SetExclusion(false);

        column.IsExcluded.ShouldBeTrue();
        databaseObject.IsExcluded.ShouldBeFalse();
    }
}
