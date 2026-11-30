using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;

namespace QueryAI.Api.IntegrationTests.Setup;

public sealed class AccountResetTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly Dictionary<string, string?> ResetEnabled = new() { ["QUERYAI_RESET_ACCOUNT"] = "true" };

    [Fact]
    public async Task Reset_flag_removes_the_account_keeps_audit_and_ends_sessions()
    {
        var cs = await postgres.CreateDatabaseAsync();
        string sessionCookie;
        await using (var factory = new QueryAIWebApplicationFactory(cs))
        {
            var created = await CreateAsync(factory.CreateApiClient());
            created.StatusCode.ShouldBe(HttpStatusCode.Created);
            sessionCookie = created.Headers.GetValues("Set-Cookie")
                .Single(c => c.StartsWith("queryai.session=", StringComparison.Ordinal))
                .Split(';')[0];
        }

        await using (var factory = new QueryAIWebApplicationFactory(cs, ResetEnabled))
        {
            _ = factory.Server;
            (await MigrationTests.CountAsync(cs, "users")).ShouldBe(0);

            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
            request.Headers.Add("Cookie", sessionCookie);
            (await factory.CreateClient().SendAsync(request, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

            var status = await ReadJsonAsync(await factory.CreateClient().GetAsync("/api/setup/status", Ct));
            status.GetProperty("accountExists").GetBoolean().ShouldBeFalse();
        }

        (await MigrationTests.ScalarAsync(cs, "SELECT COUNT(*) FROM security_audit_events WHERE event_type = 'AccountCreated'")).ShouldBe(1L);
        (await MigrationTests.ScalarAsync(cs, "SELECT COUNT(*) FROM security_audit_events WHERE event_type = 'AccountReset'")).ShouldBe(1L);
        (await MigrationTests.ScalarAsync(cs, "SELECT COUNT(*) FROM security_audit_events WHERE actor_user_id IS NOT NULL OR target_user_id IS NOT NULL")).ShouldBe(0L);
    }

    [Fact]
    public async Task Without_the_flag_restarting_keeps_the_account()
    {
        var cs = await postgres.CreateDatabaseAsync();
        await using (var factory = new QueryAIWebApplicationFactory(cs))
        {
            (await CreateAsync(factory.CreateApiClient())).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        await using (var factory = new QueryAIWebApplicationFactory(cs))
        {
            _ = factory.Server;
        }

        (await MigrationTests.CountAsync(cs, "users")).ShouldBe(1);
    }

    [Fact]
    public async Task Reset_flag_on_an_instance_without_account_starts_normally()
    {
        var cs = await postgres.CreateDatabaseAsync();

        await using var factory = new QueryAIWebApplicationFactory(cs, ResetEnabled);
        (await factory.CreateClient().GetAsync("/health/ready", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(IntegrationTestBase.Json, Ct);

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client) =>
        client.PostAsJsonAsync(
            "/api/setup/account",
            new
            {
                name = QueryAIWebApplicationFactory.AccountName,
                email = QueryAIWebApplicationFactory.AccountEmail,
                password = QueryAIWebApplicationFactory.AccountPassword,
                passwordConfirmation = QueryAIWebApplicationFactory.AccountPassword,
            },
            IntegrationTestBase.Json,
            Ct);
}
