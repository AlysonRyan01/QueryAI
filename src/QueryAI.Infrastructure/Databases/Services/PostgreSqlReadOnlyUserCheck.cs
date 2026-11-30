using Dapper;
using Npgsql;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Infrastructure.Databases.Services;

internal static class PostgreSqlReadOnlyUserCheck
{
    public static async Task<Rejection?> RunAsync(
        NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var permission = await connection.QueryFirstOrDefaultAsync<string>(new CommandDefinition(
            PostgreSqlCatalogStatements.FirstWritePermission,
            transaction: transaction,
            cancellationToken: cancellationToken));

        return permission is null ? null : Rejections.UserCanWrite(permission);
    }
}
