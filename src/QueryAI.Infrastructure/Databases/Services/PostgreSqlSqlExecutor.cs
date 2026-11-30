using System.Data;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using Dapper;
using Microsoft.Extensions.Logging;
using Npgsql;
using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Querying.Enums;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Infrastructure.Databases.Services;

internal sealed partial class PostgreSqlSqlExecutor(ILogger<PostgreSqlSqlExecutor> logger) : ISqlExecutor
{
    private const int MaxRows = 1_000;
    private const int MaxResultBytes = 5 * 1024 * 1024;
    private const int MaxCellCharacters = 10_000;
    private const int ConnectTimeoutInSeconds = 10;
    private const int CommandTimeoutInSeconds = 35;

    private static readonly string[] SessionStatements =
    [
        "SET TRANSACTION READ ONLY",
        "SET LOCAL statement_timeout = '30s'",
        "SET LOCAL search_path = pg_catalog",
        "SET LOCAL standard_conforming_strings = on",
    ];

    public DatabaseKind Kind => DatabaseKind.PostgreSql;

    public async Task<ExecutionResult> ExecuteAsync(
        ConnectionAccess access,
        string password,
        ValidatedStatement statement,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(access);
        ArgumentNullException.ThrowIfNull(statement);

        var stopwatch = new Stopwatch();
        var connected = false;
        try
        {
            await using var dataSource = PostgreSqlDataSourceFactory.Create(
                access, password, ConnectTimeoutInSeconds, "queryai-query");
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
            connected = true;
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            foreach (var setup in SessionStatements)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    setup, transaction: transaction, commandTimeout: CommandTimeoutInSeconds,
                    cancellationToken: cancellationToken));
            }

            if (await CheckAsync(connection, transaction, statement.ReferencedObjects, cancellationToken)
                is { } rejection)
            {
                return ExecutionResult.Rejected(rejection, stopwatch.Elapsed);
            }

            stopwatch.Start();
            return await ReadAsync(connection, transaction, statement.Statement, stopwatch, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var errorType = ex.GetType().Name;
            var sqlState = (ex as PostgresException)?.SqlState;
            LogFailed(logger, errorType, sqlState);
            return Classify(ex, connected, executing: stopwatch.IsRunning, stopwatch.Elapsed);
        }
    }

    private async Task<Rejection?> CheckAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        IReadOnlyList<ScopeObject> referenced,
        CancellationToken cancellationToken)
    {
        var rejection = await LogCheckAsync(
            "read_only_user",
            referenced.Count,
            () => PostgreSqlReadOnlyUserCheck.RunAsync(connection, transaction, cancellationToken));

        if (rejection is null && PostgreSqlInternalTableCheck.IsNeededFor(referenced))
        {
            rejection = await LogCheckAsync(
                "internal_tables",
                referenced.Count,
                () => PostgreSqlInternalTableCheck.RunAsync(connection, transaction, referenced, cancellationToken));
        }

        if (rejection is null && referenced.Count > 0)
        {
            rejection = await LogCheckAsync(
                "structure",
                referenced.Count,
                () => PostgreSqlStructureCheck.RunAsync(connection, transaction, referenced, cancellationToken));
        }

        return rejection;
    }

    private async Task<Rejection?> LogCheckAsync(string check, int itemCount, Func<Task<Rejection?>> run)
    {
        var stopwatch = Stopwatch.StartNew();
        var rejection = await run();
        var result = rejection?.Code.ToString() ?? "Passed";
        var duration = stopwatch.ElapsedMilliseconds;
        LogCatalogCheck(logger, check, itemCount, result, duration);
        return rejection;
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Catalog check finished check={Check} items={ItemCount} result={CheckResult} durationMs={DurationMs}")]
    private static partial void LogCatalogCheck(
        ILogger logger, string check, int itemCount, string checkResult, long durationMs);

    private static async Task<ExecutionResult> ReadAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string statement,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(statement, connection, transaction)
        {
            CommandTimeout = CommandTimeoutInSeconds,
            AllResultTypesAreUnknown = true,
        };
        var rows = new List<IReadOnlyList<string?>>();
        var truncated = false;
        var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken);
        string[] columns;
        try
        {
            columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray();
            var size = 0;
            while (await reader.ReadAsync(cancellationToken))
            {
                if (rows.Count == MaxRows)
                {
                    truncated = true;
                    break;
                }

                var row = await ReadRowAsync(reader, cancellationToken);
                size += row.Sum(cell => cell is null ? 0 : Encoding.UTF8.GetByteCount(cell));
                if (size > MaxResultBytes)
                {
                    truncated = true;
                    break;
                }

                rows.Add(row);
            }
        }
        finally
        {
            await CloseAsync(command, reader, truncated);
        }

        var duration = stopwatch.Elapsed;
        if (!truncated)
        {
            await transaction.RollbackAsync(cancellationToken);
        }

        return ExecutionResult.Succeeded(columns, rows, truncated, duration);
    }

    private static async Task<string?[]> ReadRowAsync(NpgsqlDataReader reader, CancellationToken cancellationToken)
    {
        var row = new string?[reader.FieldCount];
        var buffer = new char[MaxCellCharacters + 1];
        for (var ordinal = 0; ordinal < row.Length; ordinal++)
        {
            if (await reader.IsDBNullAsync(ordinal, cancellationToken))
            {
                continue;
            }

            using var text = await reader.GetTextReaderAsync(ordinal, cancellationToken);
            var length = await text.ReadBlockAsync(buffer, cancellationToken);
            row[ordinal] = length <= MaxCellCharacters ? new string(buffer, 0, length) : Shorten(buffer);
        }

        return row;
    }

    private static string Shorten(char[] buffer)
    {
        var length = char.IsHighSurrogate(buffer[MaxCellCharacters - 1]) ? MaxCellCharacters - 1 : MaxCellCharacters;
        return string.Concat(buffer.AsSpan(0, length), "…");
    }

    private static async Task CloseAsync(NpgsqlCommand command, NpgsqlDataReader reader, bool truncated)
    {
        if (truncated)
        {
            command.Cancel();
        }

        try
        {
            await reader.DisposeAsync();
        }
        catch (PostgresException ex) when (truncated && ex.SqlState == PostgresErrorCodes.QueryCanceled)
        {
        }
    }

    private static ExecutionResult Classify(Exception exception, bool connected, bool executing, TimeSpan duration)
    {
        var status = exception switch
        {
            PostgresException { SqlState: PostgresErrorCodes.InvalidPassword } => ExecutionStatus.CredentialsRejected,
            PostgresException { SqlState: PostgresErrorCodes.QueryCanceled } => ExecutionStatus.TimedOut,
            PostgresException => ExecutionStatus.Failed,
            TimeoutException or NpgsqlException { InnerException: TimeoutException } when connected =>
                ExecutionStatus.TimedOut,
            SocketException or TimeoutException => ExecutionStatus.Unreachable,
            NpgsqlException { InnerException: SocketException or TimeoutException } => ExecutionStatus.Unreachable,
            _ => ExecutionStatus.Failed,
        };
        var message = executing && status == ExecutionStatus.Failed
            ? (exception as PostgresException)?.MessageText
            : null;

        return ExecutionResult.Unsuccessful(status, duration, message);
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "PostgreSQL statement execution failed error={ErrorType} sqlState={SqlState}")]
    private static partial void LogFailed(ILogger logger, string errorType, string? sqlState);
}
