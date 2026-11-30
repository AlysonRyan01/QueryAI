using System.Data;
using Npgsql;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Querying.Policies;
using QueryAI.Infrastructure.Databases.Models;

namespace QueryAI.Infrastructure.Databases.Services;

internal static class PostgreSqlStructureCheck
{
    public static async Task<Rejection?> RunAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        IReadOnlyList<ScopeObject> referenced,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            PostgreSqlCatalogStatements.ReadableColumnsOfObjects, connection, transaction);
        command.Parameters.AddWithValue("schemas", referenced.Select(o => o.Schema).ToArray());
        command.Parameters.AddWithValue("names", referenced.Select(o => o.Name).ToArray());

        var rows = new List<CatalogColumnRow>();
        await using (var reader = await command.ExecuteReaderAsync(CommandBehavior.Default, cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(new CatalogColumnRow
                {
                    SchemaName = reader.GetString(0),
                    ObjectName = reader.GetString(1),
                    IsView = reader.GetBoolean(2),
                    ColumnName = reader.GetString(3),
                    DataType = reader.GetString(4),
                    Ordinal = reader.GetInt32(5),
                });
            }
        }

        var changed = StructureDrift.FindChanged(referenced, PostgreSqlSchemaReader.ToObjects(rows));
        return changed is null ? null : Rejections.StructureChanged(changed);
    }
}
