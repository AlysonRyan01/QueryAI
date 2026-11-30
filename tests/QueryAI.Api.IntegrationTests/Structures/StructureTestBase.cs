using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QueryAI.Api.IntegrationTests.Connections;
using QueryAI.Api.IntegrationTests.Infrastructure;

namespace QueryAI.Api.IntegrationTests.Structures;

public abstract class StructureTestBase(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    protected ExternalPostgresDatabase External { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    protected Guid ConnectionId { get; private set; }

    protected string StructureUrl => $"/api/connections/{ConnectionId}/structure";

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        External = await ExternalPostgresDatabase.CreateAsync(Postgres);
        Client = await CreateAccountClientAsync();
        ConnectionId = await CreateConnectionAsync("Loja");
    }

    protected async Task<Guid> CreateConnectionAsync(string name)
    {
        var response = await Client.PostAsJsonAsync(
            "/api/connections", ConnectionRequests.Save(name, External.Access, External.Password), Json, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    protected Task CreateSampleSchemaAsync() =>
        External.ExecuteAsync($"""
            CREATE SCHEMA loja;
            CREATE SCHEMA oculto;
            CREATE TABLE loja.clientes (id integer PRIMARY KEY, email character varying(80), nascimento date);
            CREATE TABLE loja.segredos (id integer);
            CREATE TABLE loja.parcial (publico text, privado text);
            CREATE VIEW loja.clientes_ids AS SELECT id FROM loja.clientes;
            CREATE MATERIALIZED VIEW loja.resumo AS SELECT count(*) AS total FROM loja.clientes;
            CREATE TABLE loja.eventos (id integer, criado date) PARTITION BY RANGE (criado);
            CREATE TABLE loja.eventos_2026 PARTITION OF loja.eventos FOR VALUES FROM ('2026-01-01') TO ('2027-01-01');
            CREATE TABLE oculto.tabela (id integer);
            GRANT SELECT ON oculto.tabela TO "{External.Access.Username}";
            GRANT USAGE ON SCHEMA loja TO "{External.Access.Username}";
            GRANT SELECT ON loja.clientes, loja.clientes_ids, loja.resumo, loja.eventos, loja.eventos_2026
                TO "{External.Access.Username}";
            GRANT SELECT (publico) ON loja.parcial TO "{External.Access.Username}";
            """);

    protected async Task<JsonElement> RefreshAsync()
    {
        var response = await Client.PostAsync($"{StructureUrl}/refresh", null, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await ReadJsonAsync(response);
    }

    protected async Task<JsonElement> ReadStructureAsync()
    {
        var response = await Client.GetAsync(StructureUrl, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await ReadJsonAsync(response);
    }

    protected static JsonElement ObjectNamed(JsonElement structure, string name) =>
        structure.GetProperty("objects").EnumerateArray().Single(o => o.GetProperty("name").GetString() == name);

    protected static JsonElement ColumnNamed(JsonElement databaseObject, string name) =>
        databaseObject.GetProperty("columns").EnumerateArray().Single(c => c.GetProperty("name").GetString() == name);
}
