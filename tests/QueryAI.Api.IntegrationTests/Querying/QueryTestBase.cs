using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Structures;

namespace QueryAI.Api.IntegrationTests.Querying;

public abstract class QueryTestBase(PostgresFixture postgres) : StructureTestBase(postgres)
{
    protected string QueriesUrl => $"/api/connections/{ConnectionId}/queries";

    protected async Task SeedShopAsync()
    {
        await External.ExecuteAsync($"""
            CREATE SCHEMA loja;
            CREATE TABLE loja.clientes (id integer PRIMARY KEY, nome text, email text, apelido text);
            CREATE TABLE loja.pedidos (id integer PRIMARY KEY, cliente_id integer, total numeric(10,2), criado_em timestamp);
            INSERT INTO loja.clientes VALUES (1, 'Ana', 'MARCADOR-EMAIL-ANA', NULL), (2, 'Bruno', 'MARCADOR-EMAIL-BRUNO', '');
            INSERT INTO loja.pedidos VALUES (1, 1, 10.50, '2026-01-02 10:00'), (2, 1, 4.50, '2026-02-03 11:00'), (3, 2, 7.00, '2026-03-04 12:00');
            CREATE TABLE loja.numeros AS SELECT n AS valor FROM generate_series(1, 3000) AS n;
            CREATE TABLE loja.textos AS SELECT n AS id, repeat('x', 9000) AS corpo FROM generate_series(1, 900) AS n;
            CREATE TABLE loja.longo AS SELECT repeat('y', 25000) AS corpo;
            GRANT USAGE ON SCHEMA loja TO "{External.Access.Username}";
            GRANT SELECT ON ALL TABLES IN SCHEMA loja TO "{External.Access.Username}";
            """);
        await RefreshAsync();
    }

    protected async Task<JsonElement> RunAsync(string statement)
    {
        var response = await Client.PostAsJsonAsync(QueriesUrl, new { statement }, Json, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await ReadJsonAsync(response);
    }

    protected static string? StatusOf(JsonElement result) => result.GetProperty("status").GetString();

    protected static string? RejectionOf(JsonElement result) =>
        result.GetProperty("rejection").ValueKind == JsonValueKind.Null
            ? null
            : result.GetProperty("rejection").GetProperty("code").GetString();

    protected static List<List<string?>> RowsOf(JsonElement result) =>
        result.GetProperty("rows").EnumerateArray()
            .Select(row => row.EnumerateArray().Select(cell => cell.GetString()).ToList())
            .ToList();
}
