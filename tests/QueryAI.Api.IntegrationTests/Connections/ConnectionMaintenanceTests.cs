using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;
using QueryAI.Domain.Connections.Enums;

namespace QueryAI.Api.IntegrationTests.Connections;

public sealed class ConnectionMaintenanceTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    private ExternalPostgresDatabase _external = null!;
    private HttpClient _client = null!;
    private Guid _id;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _external = await ExternalPostgresDatabase.CreateAsync(Postgres);
        _client = await CreateAccountClientAsync();
        var created = await _client.PostAsJsonAsync(
            "/api/connections", ConnectionRequests.Save("Externa", _external.Access, _external.Password), Json, Ct);
        _id = (await ReadJsonAsync(created)).GetProperty("id").GetGuid();
    }

    private string Url => $"/api/connections/{_id}";

    private async Task<string?> TestStatusAsync(HttpClient client)
    {
        var response = await client.PostAsync($"{Url}/test", null, Ct);
        return (await ReadJsonAsync(response)).GetProperty("status").GetString();
    }

    [Fact]
    public async Task Get_returns_the_connection_without_the_password()
    {
        var response = await _client.GetAsync(Url, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var text = await response.Content.ReadAsStringAsync(Ct);
        text.ShouldNotContain(_external.Password);
        text.ShouldNotContain("password", Case.Insensitive);
        (await ReadJsonAsync(response)).GetProperty("name").GetString().ShouldBe("Externa");
    }

    [Fact]
    public async Task Put_replaces_data_and_password_and_audits()
    {
        const string wrong = "Replacement-Secret-77";

        var response = await _client.PutAsJsonAsync(
            Url, ConnectionRequests.Save("Renomeada", _external.Access, wrong, "Nova"), Json, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var text = await response.Content.ReadAsStringAsync(Ct);
        text.ShouldNotContain(wrong);
        (await ReadJsonAsync(response)).GetProperty("name").GetString().ShouldBe("Renomeada");
        (await TestStatusAsync(_client)).ShouldBe(nameof(ConnectionTestStatus.CredentialsRejected));
        Factory.Logs.AllText.ShouldNotContain(wrong);
        Factory.Logs.AllText.ShouldNotContain(_external.Password);
        (await CountEventsAsync("ConnectionUpdated")).ShouldBe(1);
    }

    [Fact]
    public async Task Put_without_the_password_is_rejected_and_changes_nothing()
    {
        var response = await _client.PutAsJsonAsync(
            Url, ConnectionRequests.Save("Renomeada", _external.Access, null), Json, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadJsonAsync(response)).GetProperty("errors").TryGetProperty("password", out _).ShouldBeTrue();
        (await ReadJsonAsync(await _client.GetAsync(Url, Ct))).GetProperty("name").GetString().ShouldBe("Externa");
        (await TestStatusAsync(_client)).ShouldBe(nameof(ConnectionTestStatus.Succeeded));
    }

    [Fact]
    public async Task Put_with_the_name_of_another_connection_is_a_conflict()
    {
        await _client.PostAsJsonAsync(
            "/api/connections", ConnectionRequests.Save("Outra", _external.Access, _external.Password), Json, Ct);

        var response = await _client.PutAsJsonAsync(
            Url, ConnectionRequests.Save("outra", _external.Access, _external.Password), Json, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadProblemCodeAsync(response)).ShouldBe("connection_name_taken");
    }

    [Fact]
    public async Task Delete_removes_the_credential_and_later_calls_are_not_found()
    {
        (await _client.DeleteAsync(Url, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await MigrationTests.CountAsync(Factory.ConnectionString, "database_connections")).ShouldBe(0);
        (await CountEventsAsync("ConnectionRemoved")).ShouldBe(1);
        var responses = new[]
        {
            await _client.GetAsync(Url, Ct),
            await _client.PutAsJsonAsync(
                Url, ConnectionRequests.Save("Externa", _external.Access, _external.Password), Json, Ct),
            await _client.DeleteAsync(Url, Ct),
            await _client.PostAsync($"{Url}/test", null, Ct),
        };
        foreach (var response in responses)
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await ReadProblemCodeAsync(response)).ShouldBe("connection_not_found");
        }
    }

    [Fact]
    public async Task A_changed_encryption_key_is_recovered_by_editing_with_the_password()
    {
        var otherKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        await using var restarted = new QueryAIWebApplicationFactory(
            Factory.ConnectionString,
            new Dictionary<string, string?> { ["QUERYAI_ENCRYPTION_KEY"] = otherKey });
        var client = restarted.CreateApiClient();
        (await LoginAsync(client, QueryAIWebApplicationFactory.AccountEmail, QueryAIWebApplicationFactory.AccountPassword))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        (await TestStatusAsync(client)).ShouldBe(nameof(ConnectionTestStatus.CredentialsUnreadable));
        (await client.GetAsync("/api/connections", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var update = await client.PutAsJsonAsync(
            Url, ConnectionRequests.Save("Externa", _external.Access, _external.Password), Json, Ct);

        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await TestStatusAsync(client)).ShouldBe(nameof(ConnectionTestStatus.Succeeded));
    }

    private async Task<long> CountEventsAsync(string eventType) =>
        (long)(await MigrationTests.ScalarAsync(
            Factory.ConnectionString,
            $"SELECT COUNT(*) FROM security_audit_events WHERE event_type = '{eventType}'"))!;
}
