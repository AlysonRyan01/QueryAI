using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Domain.Tests.Connections;

public sealed class DatabaseConnectionCreateTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static readonly ConnectionAccess Access =
        new(DatabaseKind.PostgreSql, "db.empresa.local", 5432, "vendas", "leitor", true);

    [Fact]
    public void Create_normalizes_name_and_description()
    {
        var connection = DatabaseConnection.Create("  Vendas Produção ", "   ", Access, Now);

        connection.Name.ShouldBe("Vendas Produção");
        connection.NormalizedName.ShouldBe("VENDAS PRODUÇÃO");
        connection.Description.ShouldBeNull();
        connection.Access.ShouldBe(Access);
        connection.CreatedAtUtc.ShouldBe(Now);
        connection.UpdatedAtUtc.ShouldBe(Now);
        connection.Id.ShouldNotBe(Guid.Empty);
        connection.PasswordCiphertext.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(" a ")]
    [InlineData("")]
    public void Create_rejects_short_name(string name) =>
        Should.Throw<ArgumentException>(() => DatabaseConnection.Create(name, null, Access, Now));

    [Fact]
    public void Create_rejects_name_longer_than_80() =>
        Should.Throw<ArgumentException>(() => DatabaseConnection.Create(new string('a', 81), null, Access, Now));

    [Fact]
    public void Create_rejects_description_longer_than_500() =>
        Should.Throw<ArgumentException>(
            () => DatabaseConnection.Create("Vendas", new string('a', 501), Access, Now));

    [Theory]
    [InlineData("/var/run/postgresql")]
    [InlineData("a,b")]
    [InlineData("srv\\inst")]
    [InlineData("my host")]
    [InlineData("-host")]
    [InlineData("host;Password=x")]
    [InlineData("")]
    public void Create_rejects_invalid_host(string host) =>
        Should.Throw<ArgumentException>(
            () => DatabaseConnection.Create("Vendas", null, Access with { Host = host }, Now));

    [Theory]
    [InlineData("10.0.0.5")]
    [InlineData("2001:db8::1")]
    [InlineData("sql_server")]
    [InlineData("db-1.empresa.local")]
    public void Create_accepts_valid_host(string host) =>
        DatabaseConnection.Create("Vendas", null, Access with { Host = host }, Now).Host.ShouldBe(host);

    [Theory]
    [InlineData(0)]
    [InlineData(65536)]
    public void Create_rejects_port_out_of_range(int port) =>
        Should.Throw<ArgumentException>(
            () => DatabaseConnection.Create("Vendas", null, Access with { Port = port }, Now));

    [Fact]
    public void Create_rejects_blank_database_and_long_username()
    {
        Should.Throw<ArgumentException>(
            () => DatabaseConnection.Create("Vendas", null, Access with { Database = " " }, Now));
        Should.Throw<ArgumentException>(
            () => DatabaseConnection.Create("Vendas", null, Access with { Username = new string('u', 129) }, Now));
    }

    [Fact]
    public void Update_replaces_the_data_and_keeps_the_creation_date()
    {
        var connection = DatabaseConnection.Create("Vendas", "Antiga", Access, Now);
        var changed = Access with { Kind = DatabaseKind.SqlServer, Host = "sql.local", Port = 1433 };

        connection.Update(" Financeiro ", null, changed, Now.AddHours(1));

        connection.Name.ShouldBe("Financeiro");
        connection.NormalizedName.ShouldBe("FINANCEIRO");
        connection.Description.ShouldBeNull();
        connection.Access.ShouldBe(changed);
        connection.CreatedAtUtc.ShouldBe(Now);
        connection.UpdatedAtUtc.ShouldBe(Now.AddHours(1));
    }

    [Fact]
    public void Update_with_invalid_data_changes_nothing()
    {
        var connection = DatabaseConnection.Create("Vendas", null, Access, Now);

        Should.Throw<ArgumentException>(
            () => connection.Update("Outra", null, Access with { Port = 0 }, Now.AddHours(1)));

        connection.Name.ShouldBe("Vendas");
        connection.UpdatedAtUtc.ShouldBe(Now);
    }

    [Fact]
    public void SetPassword_rejects_empty_ciphertext() =>
        Should.Throw<ArgumentException>(
            () => DatabaseConnection.Create("Vendas", null, Access, Now).SetPassword([]));
}
