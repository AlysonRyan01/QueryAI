using Npgsql;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Api.IntegrationTests.Infrastructure;

public sealed class ExternalPostgresDatabase
{
    private ExternalPostgresDatabase(ConnectionAccess access, string password)
    {
        Access = access;
        Password = password;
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
        return new ExternalPostgresDatabase(access, password);
    }
}
