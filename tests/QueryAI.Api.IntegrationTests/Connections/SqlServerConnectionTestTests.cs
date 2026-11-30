using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Api.IntegrationTests.Connections;

public sealed class SqlServerConnectionTestTests(PostgresFixture postgres, SqlServerFixture sqlServer)
    : IntegrationTestBase(postgres)
{
    private ExternalSqlServerDatabase _external = null!;
    private HttpClient _client = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _external = await ExternalSqlServerDatabase.CreateAsync(sqlServer);
        _client = await CreateAccountClientAsync();
    }

    private async Task<string?> TestAsync(ConnectionAccess access, string password)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/connections/test", ConnectionRequests.Draft(access, password), Json, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await ReadJsonAsync(response)).GetProperty("status").GetString();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Valid_credentials_succeed_with_and_without_encryption(bool useEncryption) =>
        (await TestAsync(_external.Access with { UseEncryption = useEncryption }, _external.Password))
            .ShouldBe(nameof(ConnectionTestStatus.Succeeded));

    [Fact]
    public async Task Wrong_password_is_rejected() =>
        (await TestAsync(_external.Access, "Senha-errada-1"))
            .ShouldBe(nameof(ConnectionTestStatus.CredentialsRejected));

    [Fact]
    public async Task Missing_database_fails() =>
        (await TestAsync(_external.Access with { Database = "banco_inexistente" }, _external.Password))
            .ShouldBe(nameof(ConnectionTestStatus.Failed));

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
}
