using System.Net;
using System.Net.Http.Json;
using Npgsql;
using QueryAI.Api.IntegrationTests.Infrastructure;

namespace QueryAI.Api.IntegrationTests.Operations;

public sealed class MigrationTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Restarting_is_idempotent_and_preserves_data()
    {
        var connectionString = await postgres.CreateDatabaseAsync();

        await using (var first = new QueryAIWebApplicationFactory(connectionString))
        {
            var created = await first.CreateApiClient().PostAsJsonAsync("/api/setup/account", new
            {
                name = QueryAIWebApplicationFactory.AccountName,
                email = QueryAIWebApplicationFactory.AccountEmail,
                password = QueryAIWebApplicationFactory.AccountPassword,
                passwordConfirmation = QueryAIWebApplicationFactory.AccountPassword,
            }, IntegrationTestBase.Json, Ct);
            created.StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        var historyBefore = await CountAsync(connectionString, "__ef_migrations_history");

        await using (var second = new QueryAIWebApplicationFactory(connectionString))
        {
            _ = second.Server;
        }

        (await CountAsync(connectionString, "__ef_migrations_history")).ShouldBe(historyBefore);
        (await CountAsync(connectionString, "users")).ShouldBe(1);
    }

    [Fact]
    public async Task Concurrent_startups_both_succeed_without_creating_accounts()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var a = new QueryAIWebApplicationFactory(connectionString);
        await using var b = new QueryAIWebApplicationFactory(connectionString);

        await Task.WhenAll(Task.Run(() => a.Server, Ct), Task.Run(() => b.Server, Ct));

        (await CountAsync(connectionString, "users")).ShouldBe(0);
    }

    [Fact]
    public async Task Database_rejects_a_second_account_row()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using (var factory = new QueryAIWebApplicationFactory(connectionString))
        {
            _ = factory.Server;
        }

        await InsertUserAsync(connectionString, "a@queryai.test");

        var ex = await Should.ThrowAsync<PostgresException>(() => InsertUserAsync(connectionString, "b@queryai.test"));
        ex.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
    }

    internal static async Task<long> CountAsync(string connectionString, string table) =>
        (long)(await ScalarAsync(connectionString, $"SELECT COUNT(*) FROM {table}"))!;

    internal static async Task<object?> ScalarAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync(Ct);
    }

    private static async Task InsertUserAsync(string connectionString, string email)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO users (id, name, email, normalized_email, password_hash, failed_login_count, security_stamp, created_at_utc, updated_at_utc)
            VALUES (gen_random_uuid(), 'Conta', @email, upper(@email), 'hash', 0, gen_random_uuid(), now(), now())
            """,
            connection);
        command.Parameters.AddWithValue("email", email);
        await command.ExecuteNonQueryAsync(Ct);
    }
}
