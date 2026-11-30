using System.Net;
using System.Net.Http.Json;
using System.Text;
using Npgsql;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Api.IntegrationTests.Connections;

public sealed class ConnectionCreateTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    private const string Password = "Plain-Connection-Password-42";

    private static readonly ConnectionAccess Access =
        new(DatabaseKind.PostgreSql, "db.empresa.local", 5432, "vendas", "leitor", true);

    [Fact]
    public async Task Create_returns_201_without_the_password_and_stores_it_encrypted()
    {
        var client = await CreateAccountClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/connections", ConnectionRequests.Save("Vendas", Access, Password, "Base de vendas"), Json, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await ReadJsonAsync(response);
        var id = body.GetProperty("id").GetGuid();
        response.Headers.Location!.ToString().ShouldBe($"/api/connections/{id}");
        body.GetProperty("name").GetString().ShouldBe("Vendas");
        body.GetProperty("kind").GetString().ShouldBe("PostgreSql");
        body.GetProperty("database").GetString().ShouldBe("vendas");
        body.GetProperty("description").GetString().ShouldBe("Base de vendas");
        body.TryGetProperty("password", out _).ShouldBeFalse();
        body.TryGetProperty("passwordCiphertext", out _).ShouldBeFalse();

        var stored = (byte[])(await MigrationTests.ScalarAsync(
            Factory.ConnectionString, "SELECT password_ciphertext FROM database_connections"))!;
        Encoding.UTF8.GetString(stored).ShouldNotContain(Password);

        var details = (string)(await MigrationTests.ScalarAsync(
            Factory.ConnectionString,
            "SELECT details::text FROM security_audit_events WHERE event_type = 'ConnectionCreated'"))!;
        details.ShouldContain(id.ToString());
        details.ShouldContain("Vendas");
    }

    [Fact]
    public async Task List_is_ordered_by_name_and_has_no_password()
    {
        var client = await CreateAccountClientAsync();
        foreach (var name in new[] { "zeta", "Alfa", "meio" })
        {
            (await client.PostAsJsonAsync("/api/connections", ConnectionRequests.Save(name, Access, Password), Json, Ct))
                .StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        var response = await client.GetAsync("/api/connections", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var text = await response.Content.ReadAsStringAsync(Ct);
        text.ShouldNotContain(Password);
        text.ShouldNotContain("password", Case.Insensitive);
        var list = await ReadJsonAsync(response);
        list.EnumerateArray().Select(c => c.GetProperty("name").GetString()).ShouldBe(["Alfa", "meio", "zeta"]);
    }

    [Fact]
    public async Task Duplicate_name_is_a_conflict()
    {
        var client = await CreateAccountClientAsync();
        await client.PostAsJsonAsync("/api/connections", ConnectionRequests.Save("Vendas", Access, Password), Json, Ct);

        var response = await client.PostAsJsonAsync(
            "/api/connections", ConnectionRequests.Save(" vendas ", Access, Password), Json, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadProblemCodeAsync(response)).ShouldBe("connection_name_taken");
    }

    [Fact]
    public async Task Invalid_fields_are_reported_by_name()
    {
        var client = await CreateAccountClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/connections",
            ConnectionRequests.Save("a", Access with { Host = "a,b", Port = 0 }, null),
            Json,
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");
        errors.EnumerateObject().Select(e => e.Name).Order().ShouldBe(["host", "name", "password", "port"]);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "database_connections")).ShouldBe(0);
    }

    [Fact]
    public async Task The_instance_database_is_accepted_like_any_other()
    {
        var client = await CreateAccountClientAsync();
        var internalDatabase = new NpgsqlConnectionStringBuilder(Factory.ConnectionString);

        var response = await client.PostAsJsonAsync(
            "/api/connections",
            ConnectionRequests.Save(
                "Interno",
                Access with { Host = internalDatabase.Host!, Database = internalDatabase.Database! },
                Password),
            Json,
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }
}
