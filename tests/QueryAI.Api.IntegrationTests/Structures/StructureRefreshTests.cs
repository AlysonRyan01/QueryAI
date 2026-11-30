using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Connections;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Domain.Structures.Enums;

namespace QueryAI.Api.IntegrationTests.Structures;

public sealed class StructureRefreshTests(PostgresFixture postgres) : StructureTestBase(postgres)
{
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await CreateSampleSchemaAsync();
        await RefreshAsync();
    }

    private async Task BlockAsync(string objectName, string? columnName = null)
    {
        var databaseObject = ObjectNamed(await ReadStructureAsync(), objectName);
        var path = columnName is null
            ? $"objects/{databaseObject.GetProperty("id").GetGuid()}"
            : $"columns/{ColumnNamed(databaseObject, columnName).GetProperty("id").GetGuid()}";
        var response = await Client.PutAsJsonAsync($"{StructureUrl}/{path}", new { isExcluded = true }, Json, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private async Task UpdateConnectionAsync(string name, int port)
    {
        var response = await Client.PutAsJsonAsync(
            $"/api/connections/{ConnectionId}",
            ConnectionRequests.Save(name, External.Access with { Port = port }, External.Password),
            Json,
            Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Exclusions_survive_and_changes_are_summarized()
    {
        await BlockAsync("clientes", "email");
        await BlockAsync("parcial");
        await BlockAsync("eventos", "criado");
        await BlockAsync("resumo");
        await External.ExecuteAsync($"""
            ALTER TABLE loja.clientes RENAME COLUMN email TO contato;
            ALTER TABLE loja.clientes ADD COLUMN telefone text;
            DROP TABLE loja.parcial;
            CREATE TABLE loja.cupons (id integer, codigo text);
            GRANT SELECT ON loja.cupons TO "{External.Access.Username}";
            """);

        var summary = (await RefreshAsync()).GetProperty("summary");
        var structure = await ReadStructureAsync();

        summary.GetProperty("addedObjects").GetInt32().ShouldBe(1);
        summary.GetProperty("removedObjects").GetInt32().ShouldBe(1);
        summary.GetProperty("addedColumns").GetInt32().ShouldBe(2);
        summary.GetProperty("removedColumns").GetInt32().ShouldBe(1);
        summary.GetProperty("discardedExclusions").EnumerateArray().Select(e => e.GetString())
            .ShouldBe(["loja.clientes.email", "loja.parcial"]);
        ColumnNamed(ObjectNamed(structure, "eventos"), "criado").GetProperty("isExcluded").GetBoolean().ShouldBeTrue();
        ObjectNamed(structure, "resumo").GetProperty("isExcluded").GetBoolean().ShouldBeTrue();
        ObjectNamed(structure, "cupons").GetProperty("isExcluded").GetBoolean().ShouldBeFalse();
        ColumnNamed(ObjectNamed(structure, "clientes"), "contato").GetProperty("isExcluded").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Items_that_stop_being_readable_disappear()
    {
        await External.ExecuteAsync($"REVOKE SELECT ON loja.eventos FROM \"{External.Access.Username}\"");

        await RefreshAsync();

        (await ReadStructureAsync()).GetProperty("objects").EnumerateArray()
            .Select(o => o.GetProperty("name").GetString())
            .ShouldNotContain("eventos");
    }

    [Fact]
    public async Task A_changed_encryption_key_keeps_the_copy()
    {
        var otherKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        await using var restarted = new QueryAIWebApplicationFactory(
            Factory.ConnectionString,
            new Dictionary<string, string?> { ["QUERYAI_ENCRYPTION_KEY"] = otherKey });
        var client = restarted.CreateApiClient();
        (await LoginAsync(client, QueryAIWebApplicationFactory.AccountEmail, QueryAIWebApplicationFactory.AccountPassword))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        var refresh = await ReadJsonAsync(await client.PostAsync($"{StructureUrl}/refresh", null, Ct));
        var structure = await ReadJsonAsync(await client.GetAsync(StructureUrl, Ct));

        refresh.GetProperty("status").GetString().ShouldBe(nameof(StructureReadStatus.CredentialsUnreadable));
        structure.GetProperty("objects").GetArrayLength().ShouldBe(5);
    }

    [Fact]
    public async Task Changing_the_destination_outdates_the_structure_until_it_is_read_again()
    {
        await UpdateConnectionAsync("Outro nome", External.Access.Port);
        (await ReadStructureAsync()).GetProperty("outdated").GetBoolean().ShouldBeFalse();

        await UpdateConnectionAsync("Loja", 1);
        var outdated = await ReadStructureAsync();
        outdated.GetProperty("outdated").GetBoolean().ShouldBeTrue();
        outdated.GetProperty("objects").GetArrayLength().ShouldBe(5);

        (await RefreshAsync()).GetProperty("status").GetString().ShouldBe(nameof(StructureReadStatus.Unreachable));
        (await ReadStructureAsync()).GetProperty("outdated").GetBoolean().ShouldBeTrue();

        await UpdateConnectionAsync("Loja", External.Access.Port);
        await RefreshAsync();

        (await ReadStructureAsync()).GetProperty("outdated").GetBoolean().ShouldBeFalse();
    }
}
