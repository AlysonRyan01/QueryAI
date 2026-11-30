using System.Net.Sockets;
using Dapper;
using Microsoft.Extensions.Logging;
using Npgsql;
using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Application.Abstractions.Databases.Models;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;
using QueryAI.Infrastructure.Databases.Models;

namespace QueryAI.Infrastructure.Databases.Services;

internal sealed partial class PostgreSqlSchemaReader(ILogger<PostgreSqlSchemaReader> logger) : ISchemaReader
{
    private const int MaxColumns = 200_000;
    private const int ConnectTimeoutInSeconds = 10;
    private const int CommandTimeoutInSeconds = 55;
    private const string ReadOnlyStatement = "SET TRANSACTION READ ONLY";
    private const string StatementTimeoutStatement = "SET LOCAL statement_timeout = '55s'";

    public DatabaseKind Kind => DatabaseKind.PostgreSql;

    public async Task<SchemaReadResult> ReadAsync(
        ConnectionAccess access, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(access);

        var connected = false;
        try
        {
            await using var dataSource = PostgreSqlDataSourceFactory.Create(
                access, password, ConnectTimeoutInSeconds, "queryai-structure-read");
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            connected = true;
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await connection.ExecuteAsync(Define(ReadOnlyStatement, transaction, cancellationToken));
            await connection.ExecuteAsync(Define(StatementTimeoutStatement, transaction, cancellationToken));
            LogStatement(logger, PostgreSqlCatalogStatements.AllReadableColumns);
            var rows = (await connection.QueryAsync<CatalogColumnRow>(
                Define(PostgreSqlCatalogStatements.AllReadableColumns, transaction, cancellationToken))).AsList();
            await transaction.RollbackAsync(cancellationToken);

            return rows.Count > MaxColumns
                ? SchemaReadResult.Failure(StructureReadStatus.TooLarge)
                : SchemaReadResult.Success(ToObjects(rows));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var errorType = ex.GetType().Name;
            var causeType = ex.InnerException?.GetType().Name;
            var sqlState = (ex as PostgresException)?.SqlState;
            LogFailed(logger, errorType, causeType, sqlState);
            return SchemaReadResult.Failure(Classify(ex, connected));
        }
    }

    private static CommandDefinition Define(
        string statement, NpgsqlTransaction transaction, CancellationToken cancellationToken) =>
        new(statement, transaction: transaction, commandTimeout: CommandTimeoutInSeconds,
            cancellationToken: cancellationToken);

    internal static List<ObservedObject> ToObjects(IEnumerable<CatalogColumnRow> rows) =>
        rows.GroupBy(row => (row.SchemaName, row.ObjectName))
            .Select(group => new ObservedObject(
                group.Key.SchemaName,
                group.Key.ObjectName,
                group.First().IsView ? DatabaseObjectKind.View : DatabaseObjectKind.Table,
                group.Select(row => new ObservedColumn(row.ColumnName, row.DataType, row.Ordinal)).ToList()))
            .ToList();

    private static StructureReadStatus Classify(Exception exception, bool connected) => exception switch
    {
        PostgresException { SqlState: PostgresErrorCodes.InvalidPassword } => StructureReadStatus.CredentialsRejected,
        PostgresException { SqlState: PostgresErrorCodes.QueryCanceled } => StructureReadStatus.TimedOut,
        PostgresException => StructureReadStatus.Failed,
        TimeoutException or NpgsqlException { InnerException: TimeoutException } when connected =>
            StructureReadStatus.TimedOut,
        SocketException or TimeoutException => StructureReadStatus.Unreachable,
        NpgsqlException { InnerException: SocketException or TimeoutException } => StructureReadStatus.Unreachable,
        _ => StructureReadStatus.Failed,
    };

    [LoggerMessage(Level = LogLevel.Debug, Message = "Catalog statement: {Statement}")]
    private static partial void LogStatement(ILogger logger, string statement);

    [LoggerMessage(Level = LogLevel.Information,
        Message = "PostgreSQL structure read failed error={ErrorType} cause={CauseType} sqlState={SqlState}")]
    private static partial void LogFailed(ILogger logger, string errorType, string? causeType, string? sqlState);
}
