using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Api.IntegrationTests.Connections;

public sealed class PostgreSqlConnectionTestTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    private ExternalPostgresDatabase _external = null!;
    private HttpClient _client = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _external = await ExternalPostgresDatabase.CreateAsync(Postgres);
        _client = await CreateAccountClientAsync();
    }

    private async Task<string?> TestAsync(ConnectionAccess access, string password)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/connections/test", ConnectionRequests.Draft(access, password), Json, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await ReadJsonAsync(response)).GetProperty("status").GetString();
    }

    [Fact]
    public async Task Valid_credentials_succeed() =>
        (await TestAsync(_external.Access, _external.Password)).ShouldBe(nameof(ConnectionTestStatus.Succeeded));

    [Fact]
    public async Task Wrong_password_is_rejected() =>
        (await TestAsync(_external.Access, "senha-errada"))
            .ShouldBe(nameof(ConnectionTestStatus.CredentialsRejected));

    [Fact]
    public async Task Unknown_host_is_unreachable() =>
        (await TestAsync(_external.Access with { Host = "host-inexistente.invalid" }, _external.Password))
            .ShouldBe(nameof(ConnectionTestStatus.Unreachable));

    [Fact]
    public async Task Closed_port_is_unreachable() =>
        (await TestAsync(_external.Access with { Port = 1 }, _external.Password))
            .ShouldBe(nameof(ConnectionTestStatus.Unreachable));

    [Fact]
    public async Task Silent_address_answers_unreachable_within_15_seconds()
    {
        var watch = Stopwatch.StartNew();

        var status = await TestAsync(_external.Access with { Host = "10.255.255.1" }, _external.Password);

        status.ShouldBe(nameof(ConnectionTestStatus.Unreachable));
        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(15));
    }

    [Fact]
    public async Task Missing_database_fails() =>
        (await TestAsync(_external.Access with { Database = "banco_inexistente" }, _external.Password))
            .ShouldBe(nameof(ConnectionTestStatus.Failed));

    [Fact]
    public async Task Encryption_required_against_a_server_without_ssl_fails() =>
        (await TestAsync(_external.Access with { UseEncryption = true }, _external.Password))
            .ShouldBe(nameof(ConnectionTestStatus.Failed));

    [Fact]
    public async Task Saved_connection_can_be_tested()
    {
        var created = await _client.PostAsJsonAsync(
            "/api/connections", ConnectionRequests.Save("Externa", _external.Access, _external.Password), Json, Ct);
        var id = (await ReadJsonAsync(created)).GetProperty("id").GetGuid();

        var response = await _client.PostAsync($"/api/connections/{id}/test", null, Ct);

        (await ReadJsonAsync(response)).GetProperty("status").GetString()
            .ShouldBe(nameof(ConnectionTestStatus.Succeeded));
    }

    [Fact]
    public async Task Testing_an_unknown_connection_is_not_found()
    {
        var response = await _client.PostAsync($"/api/connections/{Guid.NewGuid()}/test", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadProblemCodeAsync(response)).ShouldBe("connection_not_found");
    }
}
