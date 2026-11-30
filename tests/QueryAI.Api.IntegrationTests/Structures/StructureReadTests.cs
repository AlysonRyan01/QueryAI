using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Connections;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Structures.Enums;

namespace QueryAI.Api.IntegrationTests.Structures;

public sealed class StructureReadTests(PostgresFixture postgres) : StructureTestBase(postgres)
{
    [Fact]
    public async Task Only_readable_items_are_listed()
    {
        await CreateSampleSchemaAsync();

        (await RefreshAsync()).GetProperty("status").GetString().ShouldBe(nameof(StructureReadStatus.Succeeded));
        var structure = await ReadStructureAsync();

        var names = structure.GetProperty("objects").EnumerateArray()
            .Select(o => $"{o.GetProperty("schema").GetString()}.{o.GetProperty("name").GetString()}")
            .ToList();
        names.ShouldBe(["loja.clientes", "loja.clientes_ids", "loja.eventos", "loja.parcial", "loja.resumo"]);
        ObjectNamed(structure, "parcial").GetProperty("columns").EnumerateArray()
            .Select(c => c.GetProperty("name").GetString())
            .ShouldBe(["publico"]);
        structure.GetProperty("outdated").GetBoolean().ShouldBeFalse();
        structure.GetProperty("readAtUtc").GetDateTimeOffset()
            .ShouldBeGreaterThan(DateTimeOffset.UtcNow.AddMinutes(-5));
    }

    [Fact]
    public async Task Kinds_and_types_are_described()
    {
        await CreateSampleSchemaAsync();
        await RefreshAsync();

        var structure = await ReadStructureAsync();

        ObjectNamed(structure, "clientes").GetProperty("kind").GetString().ShouldBe("Table");
        ObjectNamed(structure, "eventos").GetProperty("kind").GetString().ShouldBe("Table");
        ObjectNamed(structure, "clientes_ids").GetProperty("kind").GetString().ShouldBe("View");
        ObjectNamed(structure, "resumo").GetProperty("kind").GetString().ShouldBe("View");
        var clientes = ObjectNamed(structure, "clientes");
        clientes.GetProperty("columns").EnumerateArray()
            .Select(c => $"{c.GetProperty("name").GetString()} {c.GetProperty("dataType").GetString()}")
            .ShouldBe(["id integer", "email character varying(80)", "nascimento date"]);
        clientes.GetProperty("isExcluded").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task The_copy_survives_an_unavailable_database()
    {
        await CreateSampleSchemaAsync();
        var before = await ReadStructureAsync();
        before.GetProperty("objects").GetArrayLength().ShouldBe(0);
        before.GetProperty("readAtUtc").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);
        await RefreshAsync();
        await Postgres.SetConnectionsAllowedAsync(
            $"Host=x;Database={External.Access.Database}", allowed: false);

        var refresh = await RefreshAsync();
        var after = await ReadStructureAsync();

        refresh.GetProperty("status").GetString().ShouldNotBe(nameof(StructureReadStatus.Succeeded));
        after.GetProperty("objects").GetArrayLength().ShouldBe(5);
    }

    [Theory]
    [InlineData("wrong-password", null, nameof(StructureReadStatus.CredentialsRejected))]
    [InlineData(null, "host-inexistente.invalid", nameof(StructureReadStatus.Unreachable))]
    public async Task Failures_are_categorized_and_save_nothing(string? password, string? host, string expected)
    {
        var access = host is null ? External.Access : External.Access with { Host = host };
        var update = await Client.PutAsJsonAsync(
            $"/api/connections/{ConnectionId}",
            ConnectionRequests.Save("Loja", access, password ?? External.Password),
            Json,
            Ct);
        update.StatusCode.ShouldBe(HttpStatusCode.OK);

        var refresh = await RefreshAsync();

        refresh.GetProperty("status").GetString().ShouldBe(expected);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "database_objects")).ShouldBe(0);
    }

    [Fact]
    public async Task Sql_server_connections_are_refused()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/connections",
            ConnectionRequests.Save(
                "Outro", External.Access with { Kind = DatabaseKind.SqlServer }, External.Password),
            Json,
            Ct);
        var id = (await ReadJsonAsync(response)).GetProperty("id").GetGuid();

        var read = await Client.GetAsync($"/api/connections/{id}/structure", Ct);
        var refresh = await Client.PostAsync($"/api/connections/{id}/structure/refresh", null, Ct);

        foreach (var refused in new[] { read, refresh })
        {
            refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await ReadProblemCodeAsync(refused)).ShouldBe("structure_not_supported");
        }
    }

    [Fact]
    public async Task Removing_the_connection_removes_the_copy()
    {
        await CreateSampleSchemaAsync();
        await RefreshAsync();

        (await Client.DeleteAsync($"/api/connections/{ConnectionId}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await MigrationTests.CountAsync(Factory.ConnectionString, "database_objects")).ShouldBe(0);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "database_columns")).ShouldBe(0);
        var read = await Client.GetAsync(StructureUrl, Ct);
        (await ReadProblemCodeAsync(read)).ShouldBe("connection_not_found");
    }

    [Fact]
    public async Task Each_read_is_logged_without_the_password()
    {
        await CreateSampleSchemaAsync();
        var refresh = await RefreshAsync();
        var structure = await ReadStructureAsync();

        var line = Factory.Logs.Lines.Single(l => l.Contains("Structure read finished", StringComparison.Ordinal));

        line.ShouldContain(ConnectionId.ToString());
        line.ShouldContain("\"UserId\"");
        line.ShouldContain("\"ObjectCount\":5");
        line.ShouldContain("\"ColumnCount\":");
        line.ShouldContain("\"ElapsedMilliseconds\":");
        line.ShouldContain(nameof(StructureReadStatus.Succeeded));
        Factory.Logs.AllText.ShouldNotContain(External.Password);
        refresh.ToString().ShouldNotContain(External.Password);
        structure.ToString().ShouldNotContain(External.Password);
    }
}
