using System.Net.Http.Json;
using Npgsql;
using QueryAI.Api.IntegrationTests.Infrastructure;

namespace QueryAI.Api.IntegrationTests.Security;

public sealed class SecretLeakTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    [Fact]
    public async Task Passwords_hashes_and_db_secrets_never_leak()
    {
        const string changed = "Account-Secret-Changed-77";
        const string wrong = "Wrong-Secret-Attempt-1";
        const string rejected = "Second-Account-Secret-88";
        var responses = new List<string>();

        var client = Factory.CreateApiClient();
        responses.Add(await (await CreateAccountAsync(client)).Content.ReadAsStringAsync(Ct));
        responses.Add(await (await CreateAccountAsync(Factory.CreateApiClient(), email: "outra@queryai.test", password: rejected)).Content.ReadAsStringAsync(Ct));
        responses.Add(await (await LoginAsync(Factory.CreateApiClient(), QueryAIWebApplicationFactory.AccountEmail, wrong)).Content.ReadAsStringAsync(Ct));
        responses.Add(await (await client.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = QueryAIWebApplicationFactory.AccountPassword, newPassword = changed }, Json, Ct)).Content.ReadAsStringAsync(Ct));
        responses.Add(await (await LoginAsync(Factory.CreateApiClient(), QueryAIWebApplicationFactory.AccountEmail, changed)).Content.ReadAsStringAsync(Ct));
        responses.Add(await (await client.GetAsync("/api/auth/me", Ct)).Content.ReadAsStringAsync(Ct));
        responses.Add(await (await Factory.CreateApiClient().GetAsync("/api/setup/status", Ct)).Content.ReadAsStringAsync(Ct));

        var secrets = new List<string> { QueryAIWebApplicationFactory.AccountPassword, changed, wrong, rejected };
        secrets.AddRange(await ReadHashesAsync());
        var dbPassword = new NpgsqlConnectionStringBuilder(Postgres.ServerConnectionString).Password;
        if (!string.IsNullOrEmpty(dbPassword))
        {
            secrets.Add(dbPassword);
        }

        var haystacks = new Dictionary<string, string>
        {
            ["logs"] = Factory.Logs.AllText,
            ["responses"] = string.Join('\n', responses),
        };
        Factory.Logs.Lines.Count.ShouldBeGreaterThan(0);

        foreach (var (where, text) in haystacks)
        {
            foreach (var secret in secrets.Where(s => s.Length >= 8))
            {
                text.Contains(secret, StringComparison.Ordinal).ShouldBeFalse($"secret leaked in {where}");
            }
        }
    }

    private async Task<List<string>> ReadHashesAsync()
    {
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand("SELECT password_hash FROM users", connection);
        var hashes = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            hashes.Add(reader.GetString(0));
        }

        return hashes;
    }
}
