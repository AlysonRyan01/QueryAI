using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Domain.Connections.Enums;

namespace QueryAI.Api.IntegrationTests.Connections;

public sealed class ConnectionSecretLeakTests(PostgresFixture postgres, SqlServerFixture sqlServer)
    : IntegrationTestBase(postgres)
{
    [Fact]
    public async Task Connection_passwords_never_appear_in_logs_or_responses()
    {
        const string wrong = "Wrong-Connection-Secret-11";
        const string invalid = "Invalid-Request-Secret-22";
        const string unreachable = "Unreachable-Host-Secret-33";
        var external = await ExternalPostgresDatabase.CreateAsync(Postgres);
        var externalSqlServer = await ExternalSqlServerDatabase.CreateAsync(sqlServer);
        var client = await CreateAccountClientAsync();
        var responses = new List<string>();

        async Task SendAsync(string url, object body) =>
            responses.Add(await (await client.PostAsJsonAsync(url, body, Json, Ct)).Content.ReadAsStringAsync(Ct));

        await SendAsync("/api/connections/test", ConnectionRequests.Draft(external.Access, external.Password));
        await SendAsync("/api/connections/test", ConnectionRequests.Draft(external.Access, wrong));
        await SendAsync("/api/connections/test", ConnectionRequests.Draft(externalSqlServer.Access, externalSqlServer.Password));
        await SendAsync("/api/connections/test", ConnectionRequests.Draft(externalSqlServer.Access, wrong));
        await SendAsync(
            "/api/connections/test",
            ConnectionRequests.Draft(external.Access with { Host = "host-inexistente.invalid" }, unreachable));
        await SendAsync("/api/connections/test", ConnectionRequests.Draft(external.Access with { Port = 0 }, invalid));
        await SendAsync("/api/connections", ConnectionRequests.Save("Externa", external.Access, external.Password));
        await SendAsync("/api/connections", ConnectionRequests.Save("Externa", external.Access, wrong));
        await SendAsync("/api/connections", ConnectionRequests.Save("x", external.Access, invalid));
        await SendAsync(
            "/api/connections/test",
            new { Kind = "Oracle", Password = invalid });

        var list = await client.GetAsync("/api/connections", Ct);
        var listText = await list.Content.ReadAsStringAsync(Ct);
        responses.Add(listText);
        var id = (await ReadJsonAsync(list))[0].GetProperty("id").GetGuid();
        var saved = await client.PostAsync($"/api/connections/{id}/test", null, Ct);
        (await ReadJsonAsync(saved)).GetProperty("status").GetString()
            .ShouldBe(nameof(ConnectionTestStatus.Succeeded));
        responses.Add(await saved.Content.ReadAsStringAsync(Ct));

        var logs = Factory.Logs.AllText;
        var responseText = string.Join('\n', responses);
        Factory.Logs.Lines.Count.ShouldBeGreaterThan(0);
        foreach (var secret in new[] { external.Password, externalSqlServer.Password, wrong, invalid, unreachable })
        {
            logs.ShouldNotContain(secret);
            responseText.ShouldNotContain(secret);
        }
    }
}
