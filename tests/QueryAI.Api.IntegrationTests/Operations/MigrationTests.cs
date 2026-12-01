using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Infrastructure.Persistence.Contexts;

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
    public async Task Upgrading_from_the_connections_version_preserves_existing_data()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            .Options;
        await using (var db = new AppDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("AddDatabaseConnections", Ct);
        }

        await InsertUserAsync(connectionString, "a@queryai.test");
        await ScalarAsync(connectionString, """
            INSERT INTO database_connections
                (id, name, normalized_name, kind, host, port, database_name, username, password_ciphertext, use_encryption, created_at_utc, updated_at_utc)
            VALUES (gen_random_uuid(), 'Loja', 'LOJA', 'PostgreSql', 'db', 5432, 'loja', 'leitor', decode('01', 'hex'), false, now(), now());
            INSERT INTO security_audit_events (id, event_type, occurred_at_utc)
            VALUES (gen_random_uuid(), 'ConnectionCreated', now())
            """);

        await using (var factory = new QueryAIWebApplicationFactory(connectionString))
        {
            _ = factory.Server;
        }

        (await CountAsync(connectionString, "users")).ShouldBe(1);
        (await CountAsync(connectionString, "security_audit_events")).ShouldBe(1);
        (await CountAsync(
            connectionString,
            "database_connections WHERE name = 'Loja' AND structure_read_at_utc IS NULL AND NOT structure_outdated"))
            .ShouldBe(1);
        (await CountAsync(connectionString, "database_objects")).ShouldBe(0);
    }

    [Fact]
    public async Task Upgrading_from_the_structure_version_preserves_blocks()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            .Options;
        await using (var db = new AppDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("AddDatabaseStructure", Ct);
        }

        await InsertUserAsync(connectionString, "a@queryai.test");
        await ScalarAsync(connectionString, """
            INSERT INTO database_connections
                (id, name, normalized_name, kind, host, port, database_name, username, password_ciphertext, use_encryption, created_at_utc, updated_at_utc, structure_read_at_utc, structure_outdated)
            VALUES ('11111111-1111-1111-1111-111111111111', 'Loja', 'LOJA', 'PostgreSql', 'db', 5432, 'loja', 'leitor', decode('01', 'hex'), false, now(), now(), now(), false);
            INSERT INTO database_objects (id, connection_id, schema_name, name, kind, is_excluded)
            VALUES ('22222222-2222-2222-2222-222222222222', '11111111-1111-1111-1111-111111111111', 'loja', 'clientes', 'Table', true);
            INSERT INTO database_columns (id, object_id, name, data_type, ordinal, is_excluded)
            VALUES (gen_random_uuid(), '22222222-2222-2222-2222-222222222222', 'email', 'text', 1, true)
            """);

        await using (var factory = new QueryAIWebApplicationFactory(connectionString))
        {
            _ = factory.Server;
        }

        (await CountAsync(connectionString, "users")).ShouldBe(1);
        (await CountAsync(connectionString, "database_connections WHERE name = 'Loja' AND structure_read_at_utc IS NOT NULL"))
            .ShouldBe(1);
        (await CountAsync(connectionString, "database_objects WHERE name = 'clientes' AND is_excluded")).ShouldBe(1);
        (await CountAsync(connectionString, "database_columns WHERE name = 'email' AND is_excluded")).ShouldBe(1);
        (await CountAsync(connectionString, "query_records")).ShouldBe(0);
    }

    [Fact]
    public async Task Upgrading_from_the_query_version_preserves_blocks_and_records()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            .Options;
        await using (var db = new AppDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("AddQueryRecords", Ct);
        }

        await InsertUserAsync(connectionString, "a@queryai.test");
        await ScalarAsync(connectionString, """
            INSERT INTO database_connections
                (id, name, normalized_name, kind, host, port, database_name, username, password_ciphertext, use_encryption, created_at_utc, updated_at_utc, structure_read_at_utc, structure_outdated)
            VALUES ('11111111-1111-1111-1111-111111111111', 'Loja', 'LOJA', 'PostgreSql', 'db', 5432, 'loja', 'leitor', decode('01', 'hex'), false, now(), now(), now(), false);
            INSERT INTO database_objects (id, connection_id, schema_name, name, kind, is_excluded)
            VALUES ('22222222-2222-2222-2222-222222222222', '11111111-1111-1111-1111-111111111111', 'loja', 'clientes', 'Table', false);
            INSERT INTO database_columns (id, object_id, name, data_type, ordinal, is_excluded)
            VALUES (gen_random_uuid(), '22222222-2222-2222-2222-222222222222', 'email', 'text', 1, true);
            INSERT INTO query_records
                (id, connection_id, connection_name, statement, status, row_count, truncated, duration_ms, created_at_utc)
            VALUES (gen_random_uuid(), '11111111-1111-1111-1111-111111111111', 'Loja', 'SELECT 1', 'Succeeded', 1, false, 2, now())
            """);

        await using (var factory = new QueryAIWebApplicationFactory(connectionString))
        {
            _ = factory.Server;
        }

        (await CountAsync(connectionString, "users")).ShouldBe(1);
        (await CountAsync(connectionString, "database_connections WHERE structure_read_at_utc IS NOT NULL")).ShouldBe(1);
        (await CountAsync(connectionString, "database_columns WHERE name = 'email' AND is_excluded")).ShouldBe(1);
        (await CountAsync(connectionString, "query_records WHERE statement = 'SELECT 1' AND question_id IS NULL"))
            .ShouldBe(1);
        (await CountAsync(connectionString, "ai_models")).ShouldBe(0);
        (await CountAsync(connectionString, "question_records")).ShouldBe(0);
    }

    [Fact]
    public async Task Upgrading_from_the_question_version_preserves_models_and_records()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            .Options;
        await using (var db = new AppDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("AddAiQuestions", Ct);
        }

        await InsertUserAsync(connectionString, "a@queryai.test");
        await ScalarAsync(connectionString, """
            INSERT INTO database_connections
                (id, name, normalized_name, kind, host, port, database_name, username, password_ciphertext, use_encryption, created_at_utc, updated_at_utc, structure_read_at_utc, structure_outdated)
            VALUES ('11111111-1111-1111-1111-111111111111', 'Loja', 'LOJA', 'PostgreSql', 'db', 5432, 'loja', 'leitor', decode('01', 'hex'), false, now(), now(), now(), false);
            INSERT INTO database_objects (id, connection_id, schema_name, name, kind, is_excluded)
            VALUES ('22222222-2222-2222-2222-222222222222', '11111111-1111-1111-1111-111111111111', 'loja', 'clientes', 'Table', false);
            INSERT INTO database_columns (id, object_id, name, data_type, ordinal, is_excluded)
            VALUES (gen_random_uuid(), '22222222-2222-2222-2222-222222222222', 'email', 'text', 1, true);
            INSERT INTO ai_models (id, model_id, name, structured_output, is_default, created_at_utc)
            VALUES (gen_random_uuid(), 'p/m', 'Modelo', false, true, now());
            INSERT INTO question_records
                (id, connection_id, connection_name, question, model_id, status, called_provider, input_tokens, output_tokens, cost, tool_rounds, duration_ms, created_at_utc)
            VALUES (gen_random_uuid(), '11111111-1111-1111-1111-111111111111', 'Loja', 'antiga', 'p/m', 'Answered', true, 10, 2, 0, 1, 5, now());
            INSERT INTO query_records
                (id, connection_id, connection_name, statement, status, row_count, truncated, duration_ms, created_at_utc)
            VALUES (gen_random_uuid(), '11111111-1111-1111-1111-111111111111', 'Loja', 'SELECT 1', 'Succeeded', 1, false, 2, now())
            """);

        await using (var factory = new QueryAIWebApplicationFactory(connectionString))
        {
            _ = factory.Server;
        }

        (await CountAsync(connectionString, "users")).ShouldBe(1);
        (await CountAsync(connectionString, "database_connections WHERE structure_read_at_utc IS NOT NULL")).ShouldBe(1);
        (await CountAsync(connectionString, "database_columns WHERE name = 'email' AND is_excluded")).ShouldBe(1);
        (await CountAsync(connectionString, "ai_models WHERE is_default")).ShouldBe(1);
        (await CountAsync(connectionString, "question_records WHERE question = 'antiga'")).ShouldBe(1);
        (await CountAsync(connectionString, "query_records")).ShouldBe(1);
        (await CountAsync(connectionString, "conversations")).ShouldBe(0);
        (await CountAsync(connectionString, "chat_settings")).ShouldBe(0);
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
