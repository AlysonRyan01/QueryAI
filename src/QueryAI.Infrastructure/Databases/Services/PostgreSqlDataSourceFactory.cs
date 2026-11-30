using Npgsql;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Infrastructure.Databases.Services;

internal static class PostgreSqlDataSourceFactory
{
    public static NpgsqlDataSource Create(
        ConnectionAccess access, string password, int connectTimeoutInSeconds, string applicationName)
    {
        var connectionString = new NpgsqlConnectionStringBuilder
        {
            Host = access.Host,
            Port = access.Port,
            Database = access.Database,
            Username = access.Username,
            Password = password,
            SslMode = access.UseEncryption ? SslMode.Require : SslMode.Disable,
            GssEncryptionMode = GssEncryptionMode.Disable,
            Pooling = false,
            Timeout = connectTimeoutInSeconds,
            IncludeErrorDetail = false,
            ApplicationName = applicationName,
        }.ConnectionString;

        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.ConfigureTypeLoading(options => options.EnableTypeLoading(false));
        return builder.Build();
    }
}
