using System.ComponentModel;
using System.Globalization;
using System.Net.Sockets;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Infrastructure.Databases.Services;

internal sealed partial class SqlServerDatabaseProvider(ILogger<SqlServerDatabaseProvider> logger)
    : IDatabaseProvider
{
    private const int ConnectTimeoutInSeconds = 10;
    private const int CannotOpenDatabase = 4060;

    private static readonly int[] CredentialErrors = [18452, 18456, 18470];
    private static readonly int[] NetworkErrors = [-2, -1, 2, 53, 258, 10060, 10061, 11001];

    public DatabaseKind Kind => DatabaseKind.SqlServer;

    public async Task<ConnectionTestStatus> TestAsync(
        ConnectionAccess access, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(access);

        try
        {
            await using var connection = new SqlConnection(BuildConnectionString(access, password));
            await connection.OpenAsync(cancellationToken);
            return ConnectionTestStatus.Succeeded;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var errorType = ex.GetType().Name;
            var causeType = ex.InnerException?.GetType().Name;
            var errorNumber = (ex as SqlException)?.Number;
            LogFailed(logger, errorType, causeType, errorNumber);
            return ex is SqlException sqlException ? Classify(sqlException) : ConnectionTestStatus.Failed;
        }
    }

    private static string BuildConnectionString(ConnectionAccess access, string password) =>
        new SqlConnectionStringBuilder
        {
            DataSource = string.Create(CultureInfo.InvariantCulture, $"tcp:{access.Host},{access.Port}"),
            InitialCatalog = access.Database,
            UserID = access.Username,
            Password = password,
            Encrypt = access.UseEncryption
                ? SqlConnectionEncryptOption.Mandatory
                : SqlConnectionEncryptOption.Optional,
            TrustServerCertificate = true,
            Pooling = false,
            ConnectRetryCount = 0,
            ConnectTimeout = ConnectTimeoutInSeconds,
            PersistSecurityInfo = false,
            ApplicationName = "queryai-connection-test",
        }.ConnectionString;

    private static ConnectionTestStatus Classify(SqlException exception)
    {
        var numbers = exception.Errors.Cast<SqlError>().Select(e => e.Number).ToList();
        if (numbers.Contains(CannotOpenDatabase))
        {
            return ConnectionTestStatus.Failed;
        }

        if (numbers.Any(CredentialErrors.Contains))
        {
            return ConnectionTestStatus.CredentialsRejected;
        }

        return numbers.Any(NetworkErrors.Contains) || exception.InnerException is SocketException or Win32Exception
            ? ConnectionTestStatus.Unreachable
            : ConnectionTestStatus.Failed;
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "SQL Server connection failed error={ErrorType} cause={CauseType} number={ErrorNumber}")]
    private static partial void LogFailed(ILogger logger, string errorType, string? causeType, int? errorNumber);
}
