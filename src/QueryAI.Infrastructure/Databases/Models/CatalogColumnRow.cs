namespace QueryAI.Infrastructure.Databases.Models;

internal sealed class CatalogColumnRow
{
    public string SchemaName { get; init; } = string.Empty;

    public string ObjectName { get; init; } = string.Empty;

    public bool IsView { get; init; }

    public string ColumnName { get; init; } = string.Empty;

    public string DataType { get; init; } = string.Empty;

    public int Ordinal { get; init; }
}
