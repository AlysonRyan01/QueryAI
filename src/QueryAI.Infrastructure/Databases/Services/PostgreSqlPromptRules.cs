using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Domain.Connections.Enums;

namespace QueryAI.Infrastructure.Databases.Services;

internal sealed class PostgreSqlPromptRules : ISqlPromptRules
{
    public DatabaseKind Kind => DatabaseKind.PostgreSql;

    public string Text =>
        """
        Write a single SELECT statement for PostgreSQL. WITH, UNION and subqueries are accepted.
        Reference every table or view as schema.table and give each one a distinct alias.
        Never use SELECT * or alias.*: list the columns and qualify each one with its alias.
        Wrap in double quotes any name that has uppercase letters, spaces or special characters.
        Use only common aggregate, window, text, number, date and JSON functions.
        Do not call functions in the FROM clause and do not use parameters such as $1.
        Do not modify data or settings.
        When grouping, list in GROUP BY every selected column that is not aggregated.
        """;
}
