using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;

namespace QueryAI.Api.IntegrationTests.Setup;

public sealed class AccountSetupTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    [Fact]
    public async Task Status_reports_missing_account_on_a_fresh_instance()
    {
        var status = await ReadJsonAsync(await Factory.CreateApiClient().GetAsync("/api/setup/status", Ct));

        status.GetProperty("accountExists").GetBoolean().ShouldBeFalse();
        (await MigrationTests.CountAsync(Factory.ConnectionString, "users")).ShouldBe(0);
    }

    [Fact]
    public async Task Creating_the_account_signs_in_flips_status_and_audits()
    {
        var client = Factory.CreateApiClient();

        var created = await CreateAccountAsync(client);

        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await ReadJsonAsync(created)).GetProperty("email").GetString().ShouldBe(QueryAIWebApplicationFactory.AccountEmail);
        created.Headers.GetValues("Set-Cookie").ShouldContain(c => c.StartsWith("queryai.session=", StringComparison.Ordinal));
        (await client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var status = await ReadJsonAsync(await Factory.CreateApiClient().GetAsync("/api/setup/status", Ct));
        status.GetProperty("accountExists").GetBoolean().ShouldBeTrue();
        status.EnumerateObject().Count().ShouldBe(1);

        (await MigrationTests.ScalarAsync(Factory.ConnectionString,
            "SELECT COUNT(*) FROM security_audit_events WHERE event_type = 'AccountCreated'")).ShouldBe(1L);
    }

    [Fact]
    public async Task A_second_account_is_rejected_with_409()
    {
        await EnsureAccountAsync();

        var second = await CreateAccountAsync(Factory.CreateApiClient(), email: "outra@queryai.test");

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadProblemCodeAsync(second)).ShouldBe("account_already_exists");
        second.Headers.Contains("Set-Cookie").ShouldBeFalse();
        (await MigrationTests.CountAsync(Factory.ConnectionString, "users")).ShouldBe(1);
        (await MigrationTests.ScalarAsync(Factory.ConnectionString,
            "SELECT COUNT(*) FROM security_audit_events WHERE event_type = 'AccountCreationRejected'")).ShouldBe(1L);
    }

    [Fact]
    public async Task Concurrent_creations_produce_exactly_one_account()
    {
        var attempts = Enumerable.Range(0, 8)
            .Select(i => CreateAccountAsync(Factory.CreateApiClient(), email: $"conta{i}@queryai.test"))
            .ToList();

        var responses = await Task.WhenAll(attempts);

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).ShouldBe(attempts.Count - 1);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "users")).ShouldBe(1);
    }

    [Theory]
    [InlineData("Conta", "conta@queryai.test", "", "", "password")]
    [InlineData("Conta", "conta@queryai.test", "Account-Initial-Pass-1", "Something-Else-123", "passwordConfirmation")]
    [InlineData("Conta", "not-an-email", "Account-Initial-Pass-1", "Account-Initial-Pass-1", "email")]
    public async Task Invalid_input_returns_400_with_field_errors(
        string name, string email, string password, string confirmation, string field)
    {
        var response = await CreateAccountAsync(Factory.CreateApiClient(), name, email, password, confirmation);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadJsonAsync(response)).GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
        (await MigrationTests.CountAsync(Factory.ConnectionString, "users")).ShouldBe(0);
    }

    [Fact]
    public async Task A_short_password_is_accepted()
    {
        var response = await CreateAccountAsync(Factory.CreateApiClient(), password: "abc");

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await LoginAsync(Factory.CreateApiClient(), QueryAIWebApplicationFactory.AccountEmail, "abc"))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Missing_csrf_header_is_rejected()
    {
        var response = await Factory.CreateClient().PostAsJsonAsync("/api/setup/account",
            new { name = "Conta", email = "conta@queryai.test", password = "Account-Initial-Pass-1", passwordConfirmation = "Account-Initial-Pass-1" },
            Json, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "users")).ShouldBe(0);
    }
}
