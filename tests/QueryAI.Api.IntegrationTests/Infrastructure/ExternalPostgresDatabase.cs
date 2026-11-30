using Npgsql;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Api.IntegrationTests.Infrastructure;

public sealed class ExternalPostgresDatabase
{
    private readonly string _administratorConnectionString;

    private ExternalPostgresDatabase(ConnectionAccess access, string password, string administratorConnectionString)
    {
        Access = access;
        Password = password;
        _administratorConnectionString = administratorConnectionString;
    }

    public ConnectionAccess Access { get; }

    public string Password { get; }

    public static async Task<ExternalPostgresDatabase> CreateAsync(PostgresFixture postgres)
    {
        var suffix = Guid.NewGuid().ToString("N")[..12];
        var database = "external_" + suffix;
        var reader = "reader_" + suffix;
        var password = "Reader-" + Guid.NewGuid().ToString("N");
        await using (var connection = new NpgsqlConnection(postgres.ServerConnectionString))
        {
            await connection.OpenAsync();
            foreach (var statement in new[]
            {
                $"CREATE DATABASE \"{database}\"",
                $"CREATE ROLE \"{reader}\" LOGIN PASSWORD '{password}'",
                $"GRANT CONNECT ON DATABASE \"{database}\" TO \"{reader}\"",
            })
            {
                await using var command = new NpgsqlCommand(statement, connection);
                await command.ExecuteNonQueryAsync();
            }
        }

        var server = new NpgsqlConnectionStringBuilder(postgres.ServerConnectionString);
        var access = new ConnectionAccess(DatabaseKind.PostgreSql, server.Host!, server.Port, database, reader, false);
        var administrator = new NpgsqlConnectionStringBuilder(postgres.ServerConnectionString)
        {
            Database = database,
            Pooling = false,
        };
        return new ExternalPostgresDatabase(access, password, administrator.ConnectionString);
    }

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_administratorConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.CommandTimeout = 60;
        await command.ExecuteNonQueryAsync();
    }
}
