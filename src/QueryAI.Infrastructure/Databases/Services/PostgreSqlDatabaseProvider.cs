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
            await using var dataSource = PostgreSqlDataSourceFactory.Create(
                access, password, ConnectTimeoutInSeconds, "queryai-connection-test");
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
