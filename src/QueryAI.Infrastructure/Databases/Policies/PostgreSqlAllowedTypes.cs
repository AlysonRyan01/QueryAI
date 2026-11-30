namespace QueryAI.Infrastructure.Databases.Policies;

internal static class PostgreSqlAllowedTypes
{
    private static readonly HashSet<string> Names = new(StringComparer.Ordinal)
    {
        "int2", "int4", "int8", "smallint", "integer", "bigint", "text", "varchar", "bpchar", "char", "numeric",
        "decimal", "float4", "float8", "bool", "date", "time", "timetz", "timestamp", "timestamptz", "interval",
        "uuid", "json", "jsonb", "bytea", "money", "inet", "cidr", "macaddr", "bit", "varbit",
    };

    public static bool Contains(string name) => Names.Contains(name);
}
