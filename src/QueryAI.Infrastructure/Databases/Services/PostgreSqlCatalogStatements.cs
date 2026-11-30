namespace QueryAI.Infrastructure.Databases.Services;

internal static class PostgreSqlCatalogStatements
{
    private const string ReadableColumns =
        """
        SELECT n.nspname::text AS schemaname,
               c.relname::text AS objectname,
               c.relkind IN ('v', 'm') AS isview,
               a.attname::text AS columnname,
               pg_catalog.format_type(a.atttypid, a.atttypmod) AS datatype,
               a.attnum::int AS ordinal
        FROM pg_catalog.pg_class c
        JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
        JOIN pg_catalog.pg_attribute a ON a.attrelid = c.oid AND a.attnum > 0 AND NOT a.attisdropped
        WHERE c.relkind IN ('r', 'p', 'v', 'm', 'f')
          AND NOT c.relispartition
          AND n.nspname <> 'information_schema'
          AND n.nspname !~ '^pg_'
          AND pg_catalog.has_schema_privilege(n.oid, 'USAGE')
          AND pg_catalog.has_column_privilege(c.oid, a.attnum, 'SELECT')
        """;

    public const string AllReadableColumns = ReadableColumns +
        """

        ORDER BY 1, 2, 6
        LIMIT 200001
        """;

    public const string ReadableColumnsOfObjects = ReadableColumns +
        """

          AND EXISTS (
              SELECT 1
              FROM unnest(@schemas, @names) AS wanted(schemaname, objectname)
              WHERE wanted.schemaname = n.nspname AND wanted.objectname = c.relname)
        ORDER BY 1, 2, 6
        """;

    public const string FirstWritePermission =
        """
        SELECT found.permission
        FROM (
            SELECT 1 AS priority, 'superusuário' AS permission
            FROM pg_catalog.pg_roles r
            WHERE r.rolname = current_user AND r.rolsuper
            UNION ALL
            SELECT 2, 'criar bancos de dados'
            FROM pg_catalog.pg_roles r
            WHERE r.rolname = current_user AND r.rolcreatedb
            UNION ALL
            SELECT 3, 'criar papéis'
            FROM pg_catalog.pg_roles r
            WHERE r.rolname = current_user AND r.rolcreaterole
            UNION ALL
            SELECT 4, 'membro de ' || r.rolname
            FROM pg_catalog.pg_roles r
            WHERE r.rolname IN ('pg_write_all_data', 'pg_write_server_files', 'pg_execute_server_program')
              AND pg_catalog.pg_has_role(current_user, r.oid, 'MEMBER')
            UNION ALL
            SELECT 5, 'CREATE no banco de dados'
            WHERE pg_catalog.has_database_privilege(pg_catalog.current_database(), 'CREATE')
            UNION ALL
            SELECT 6, 'CREATE no schema ' || n.nspname
            FROM pg_catalog.pg_namespace n
            WHERE n.nspname !~ '^pg_'
              AND n.nspname <> 'information_schema'
              AND pg_catalog.has_schema_privilege(n.oid, 'CREATE')
            UNION ALL
            SELECT 7, 'escrita em ' || n.nspname || '.' || c.relname
            FROM pg_catalog.pg_class c
            JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
            WHERE c.relkind IN ('r', 'p', 'v', 'm', 'f')
              AND n.nspname !~ '^pg_'
              AND n.nspname <> 'information_schema'
              AND (pg_catalog.has_table_privilege(c.oid, 'INSERT, UPDATE, DELETE, TRUNCATE')
                   OR pg_catalog.has_any_column_privilege(c.oid, 'INSERT, UPDATE'))
        ) AS found
        ORDER BY found.priority
        LIMIT 1
        """;

    public const string QueryAiSignatureCount =
        """
        SELECT count(*)::int
        FROM pg_catalog.pg_class c
        JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = 'public'
          AND c.relname IN ('__ef_migrations_history', 'data_protection_keys', 'database_connections')
        """;
}
