using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Connections;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;
using QueryAI.Domain.Connections.Enums;

namespace QueryAI.Api.IntegrationTests.Structures;

public sealed class StructureScopeTests(PostgresFixture postgres) : StructureTestBase(postgres)
{
    private Guid _clientes;
    private Guid _email;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await CreateSampleSchemaAsync();
        await RefreshAsync();
        var clientes = ObjectNamed(await ReadStructureAsync(), "clientes");
        _clientes = clientes.GetProperty("id").GetGuid();
        _email = ColumnNamed(clientes, "email").GetProperty("id").GetGuid();
    }

    private Task<HttpResponseMessage> PutAsync(string path, object body) =>
        Client.PutAsJsonAsync($"{StructureUrl}/{path}", body, Json, Ct);

    [Fact]
    public async Task Exclusions_are_persisted_independently_and_audited()
    {
        (await PutAsync($"columns/{_email}", new { isExcluded = true })).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await PutAsync($"objects/{_clientes}", new { isExcluded = true })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var blocked = ObjectNamed(await ReadStructureAsync(), "clientes");
        blocked.GetProperty("isExcluded").GetBoolean().ShouldBeTrue();
        ColumnNamed(blocked, "email").GetProperty("isExcluded").GetBoolean().ShouldBeTrue();
        ColumnNamed(blocked, "id").GetProperty("isExcluded").GetBoolean().ShouldBeFalse();

        (await PutAsync($"objects/{_clientes}", new { isExcluded = false })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var allowed = ObjectNamed(await ReadStructureAsync(), "clientes");
        allowed.GetProperty("isExcluded").GetBoolean().ShouldBeFalse();
        ColumnNamed(allowed, "email").GetProperty("isExcluded").GetBoolean().ShouldBeTrue();

        (await MigrationTests.CountAsync(
            Factory.ConnectionString, "security_audit_events WHERE event_type = 'ConnectionScopeChanged'"))
            .ShouldBe(3);
        var details = (string)(await MigrationTests.ScalarAsync(
            Factory.ConnectionString,
            "SELECT details::text FROM security_audit_events WHERE details->>'item' = 'loja.clientes.email'"))!;
        details.ShouldContain(ConnectionId.ToString());
    }

    [Fact]
    public async Task Invalid_and_unknown_requests_are_refused()
    {
        var invalid = await PutAsync($"objects/{_clientes}", new { });
        var unknownObject = await PutAsync($"objects/{Guid.NewGuid()}", new { isExcluded = true });
        var unknownColumn = await PutAsync($"columns/{Guid.NewGuid()}", new { isExcluded = true });
        var otherConnection = await CreateConnectionAsync("Outra");
        var foreign = await Client.PutAsJsonAsync(
            $"/api/connections/{otherConnection}/structure/objects/{_clientes}", new { isExcluded = true }, Json, Ct);

        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        foreach (var response in new[] { unknownObject, unknownColumn, foreign })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await ReadProblemCodeAsync(response)).ShouldBe("structure_item_not_found");
        }
    }

    [Fact]
    public async Task Sql_server_connections_are_refused()
    {
        var created = await Client.PostAsJsonAsync(
            "/api/connections",
            ConnectionRequests.Save(
                "SqlServer", External.Access with { Kind = DatabaseKind.SqlServer }, External.Password),
            Json,
            Ct);
        var id = (await ReadJsonAsync(created)).GetProperty("id").GetGuid();

        var response = await Client.PutAsJsonAsync(
            $"/api/connections/{id}/structure/objects/{_clientes}", new { isExcluded = true }, Json, Ct);

        (await ReadProblemCodeAsync(response)).ShouldBe("structure_not_supported");
    }
}
