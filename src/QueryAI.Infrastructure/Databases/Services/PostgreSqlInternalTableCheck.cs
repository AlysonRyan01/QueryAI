using Dapper;
using Npgsql;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Infrastructure.Databases.Services;

internal static class PostgreSqlInternalTableCheck
{
    private const int SignatureSize = 3;

    private static readonly HashSet<string> InternalTables = new(StringComparer.Ordinal)
    {
        "__ef_migrations_history",
        "data_protection_keys",
        "database_columns",
        "database_connections",
        "database_objects",
        "query_records",
        "security_audit_events",
        "users",
    };

    public static bool IsNeededFor(IEnumerable<ScopeObject> referenced) => referenced.Any(HasInternalName);

    public static async Task<Rejection?> RunAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        IEnumerable<ScopeObject> referenced,
        CancellationToken cancellationToken)
    {
        var signature = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            PostgreSqlCatalogStatements.QueryAiSignatureCount,
            transaction: transaction,
            cancellationToken: cancellationToken));

        return signature == SignatureSize
            ? Rejections.InternalTable(referenced.First(HasInternalName).FullName)
            : null;
    }

    private static bool HasInternalName(ScopeObject item) =>
        item.Schema == "public" && InternalTables.Contains(item.Name);
}
