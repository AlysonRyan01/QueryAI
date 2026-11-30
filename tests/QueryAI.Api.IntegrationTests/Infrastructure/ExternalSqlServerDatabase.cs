using System.Globalization;
using Microsoft.Data.SqlClient;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Api.IntegrationTests.Infrastructure;

public sealed class ExternalSqlServerDatabase
{
    private ExternalSqlServerDatabase(ConnectionAccess access, string password)
    {
        Access = access;
        Password = password;
    }

    public ConnectionAccess Access { get; }

    public string Password { get; }

    public static async Task<ExternalSqlServerDatabase> CreateAsync(SqlServerFixture sqlServer)
    {
        var serverConnectionString = await sqlServer.GetServerConnectionStringAsync();
        var suffix = Guid.NewGuid().ToString("N")[..12];
        var database = "external_" + suffix;
        var reader = "reader_" + suffix;
        var password = "Reader-1a-" + Guid.NewGuid().ToString("N");

        await ExecuteAsync(serverConnectionString, $"CREATE DATABASE [{database}]");
        await ExecuteAsync(serverConnectionString, $"CREATE LOGIN [{reader}] WITH PASSWORD = '{password}'");
        await ExecuteAsync(
            serverConnectionString,
            $"USE [{database}]; CREATE USER [{reader}] FOR LOGIN [{reader}]; ALTER ROLE db_datareader ADD MEMBER [{reader}]");

        var dataSource = new SqlConnectionStringBuilder(serverConnectionString).DataSource;
        var parts = dataSource.Replace("tcp:", string.Empty, StringComparison.OrdinalIgnoreCase).Split(',');
        var port = parts.Length > 1 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : 1433;
        var access = new ConnectionAccess(DatabaseKind.SqlServer, parts[0], port, database, reader, true);
        return new ExternalSqlServerDatabase(access, password);
    }

    private static async Task ExecuteAsync(string connectionString, string statement)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(statement, connection);
        await command.ExecuteNonQueryAsync();
    }
}
