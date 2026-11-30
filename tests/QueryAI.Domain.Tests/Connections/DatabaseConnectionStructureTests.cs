using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Domain.Tests.Connections;

public sealed class DatabaseConnectionStructureTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static readonly ConnectionAccess Access =
        new(DatabaseKind.PostgreSql, "db.local", 5432, "loja", "leitor", false);

    private static DatabaseConnection ReadConnection()
    {
        var connection = DatabaseConnection.Create("Loja", null, Access, Now);
        connection.MarkStructureRead(Now);
        return connection;
    }

    [Fact]
    public void A_new_connection_has_no_structure()
    {
        var connection = DatabaseConnection.Create("Loja", null, Access, Now);

        connection.StructureReadAtUtc.ShouldBeNull();
        connection.StructureOutdated.ShouldBeFalse();
    }

    [Theory]
    [InlineData("kind")]
    [InlineData("host")]
    [InlineData("port")]
    [InlineData("database")]
    [InlineData("username")]
    public void Changing_the_destination_outdates_a_read_structure(string field)
    {
        var connection = ReadConnection();
        var changed = field switch
        {
            "kind" => Access with { Kind = DatabaseKind.SqlServer },
            "host" => Access with { Host = "outro.local" },
            "port" => Access with { Port = 5433 },
            "database" => Access with { Database = "outra" },
            _ => Access with { Username = "outro" },
        };

        connection.Update("Loja", null, changed, Now.AddHours(1));

        connection.StructureOutdated.ShouldBeTrue();
        connection.StructureReadAtUtc.ShouldBe(Now);
    }

    [Fact]
    public void Other_changes_keep_the_structure_current()
    {
        var connection = ReadConnection();

        connection.Update("Outro nome", "Descrição", Access with { UseEncryption = true }, Now.AddHours(1));
        connection.SetPassword([1, 2, 3]);

        connection.StructureOutdated.ShouldBeFalse();
    }

    [Fact]
    public void A_connection_never_read_is_not_outdated()
    {
        var connection = DatabaseConnection.Create("Loja", null, Access, Now);

        connection.Update("Loja", null, Access with { Host = "outro.local" }, Now);

        connection.StructureOutdated.ShouldBeFalse();
    }

    [Fact]
    public void Reading_again_clears_the_mark_and_a_later_edit_does_not_undo_it_without_changes()
    {
        var connection = ReadConnection();
        var changed = Access with { Port = 5433 };
        connection.Update("Loja", null, changed, Now);

        connection.MarkStructureRead(Now.AddHours(2));
        connection.Update("Loja", null, changed, Now.AddHours(3));

        connection.StructureOutdated.ShouldBeFalse();
        connection.StructureReadAtUtc.ShouldBe(Now.AddHours(2));
    }
}
