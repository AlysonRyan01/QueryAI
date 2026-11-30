using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Npgsql;
using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Infrastructure.Databases.Services;

internal sealed partial class PostgreSqlDatabaseProvider(ILogger<PostgreSqlDatabaseProvider> logger)
    : IDatabaseProvider
{
    private const int ConnectTimeoutInSeconds = 10;

    public DatabaseKind Kind => DatabaseKind.PostgreSql;

    public async Task<ConnectionTestStatus> TestAsync(
        ConnectionAccess access, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(access);

        try
        {
            await using var dataSource = BuildDataSource(access, password);
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            return ConnectionTestStatus.Succeeded;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var errorType = ex.GetType().Name;
            var causeType = ex.InnerException?.GetType().Name;
            var sqlState = (ex as PostgresException)?.SqlState;
            LogFailed(logger, errorType, causeType, sqlState);
            return Classify(ex);
        }
    }

    private static NpgsqlDataSource BuildDataSource(ConnectionAccess access, string password)
    {
        var builder = new NpgsqlDataSourceBuilder(BuildConnectionString(access, password));
        builder.ConfigureTypeLoading(options => options.EnableTypeLoading(false));
        return builder.Build();
    }

    private static string BuildConnectionString(ConnectionAccess access, string password) =>
        new NpgsqlConnectionStringBuilder
        {
            Host = access.Host,
            Port = access.Port,
            Database = access.Database,
            Username = access.Username,
            Password = password,
            SslMode = access.UseEncryption ? SslMode.Require : SslMode.Disable,
            GssEncryptionMode = GssEncryptionMode.Disable,
            Pooling = false,
            Timeout = ConnectTimeoutInSeconds,
            IncludeErrorDetail = false,
            ApplicationName = "queryai-connection-test",
        }.ConnectionString;

    private static ConnectionTestStatus Classify(Exception exception) => exception switch
    {
        PostgresException { SqlState: PostgresErrorCodes.InvalidPassword } => ConnectionTestStatus.CredentialsRejected,
        PostgresException => ConnectionTestStatus.Failed,
        SocketException or TimeoutException => ConnectionTestStatus.Unreachable,
        NpgsqlException { InnerException: SocketException or TimeoutException } => ConnectionTestStatus.Unreachable,
        _ => ConnectionTestStatus.Failed,
    };

    [LoggerMessage(Level = LogLevel.Information,
        Message = "PostgreSQL connection failed error={ErrorType} cause={CauseType} sqlState={SqlState}")]
    private static partial void LogFailed(ILogger logger, string errorType, string? causeType, string? sqlState);
}
