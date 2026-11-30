namespace QueryAI.Infrastructure.Databases.Policies;

internal static class PostgreSqlRecordFunctions
{
    private static readonly HashSet<string> NotAllowed = new(StringComparer.Ordinal)
    {
        "any_out", "anycompatible_out", "anycompatiblenonarray_out", "anyelement_out", "anynonarray_out",
        "hash_record", "pg_collation_for", "pg_column_compression", "pg_column_size", "pg_column_toast_chunk_id",
        "quote_nullable", "record_out", "record_send",
    };

    public static bool IsNotAllowed(string name) => NotAllowed.Contains(name);
}
