using System.Net;
using System.Net.Http.Json;
using Npgsql;
using QueryAI.Api.IntegrationTests.Infrastructure;

namespace QueryAI.Api.IntegrationTests.Auth;

public sealed class SessionTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    private const string NewPassword = "Account-New-Pass-123";

    [Fact]
    public async Task Me_requires_authentication()
    {
        var response = await Factory.CreateApiClient().GetAsync("/api/auth/me", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ReadProblemCodeAsync(response)).ShouldBe("unauthorized");
    }

    [Fact]
    public async Task Account_creation_starts_a_session()
    {
        var client = await CreateAccountClientAsync();

        var me = await ReadJsonAsync(await client.GetAsync("/api/auth/me", Ct));

        me.GetProperty("email").GetString().ShouldBe(QueryAIWebApplicationFactory.AccountEmail);
    }

    [Fact]
    public async Task Change_password_validates_and_keeps_the_session()
    {
        var client = await CreateAccountClientAsync();

        var wrongCurrent = await client.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = "Not-The-Password-1", newPassword = NewPassword }, Json, Ct);
        wrongCurrent.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ReadProblemCodeAsync(wrongCurrent)).ShouldBe("invalid_current_password");

        var same = await client.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = QueryAIWebApplicationFactory.AccountPassword, newPassword = QueryAIWebApplicationFactory.AccountPassword }, Json, Ct);
        (await ReadProblemCodeAsync(same)).ShouldBe("same_password");

        var empty = await client.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = QueryAIWebApplicationFactory.AccountPassword, newPassword = "" }, Json, Ct);
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var changed = await client.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = QueryAIWebApplicationFactory.AccountPassword, newPassword = NewPassword }, Json, Ct);
        changed.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await LoginAsync(Factory.CreateApiClient(), QueryAIWebApplicationFactory.AccountEmail, NewPassword))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var client = await CreateAccountClientAsync();

        (await client.PostAsync("/api/auth/logout", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Rotated_security_stamp_invalidates_existing_cookie()
    {
        var client = await CreateAccountClientAsync();
        (await client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        await using (var connection = new NpgsqlConnection(Factory.ConnectionString))
        {
            await connection.OpenAsync(Ct);
            await using var command = new NpgsqlCommand("UPDATE users SET security_stamp = gen_random_uuid()", connection);
            await command.ExecuteNonQueryAsync(Ct);
        }

        (await client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
