using System.Globalization;
using PgSqlParser;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Infrastructure.Databases.Services;

internal static class PostgreSqlProjectionRewriter
{
    public static string? Rewrite(ParseResult tree, ExecutionScope scope)
    {
        var expected = QualifiedTables(tree).Count();
        var replaced = 0;
        var failed = false;

        tree.Rewrite(visit =>
        {
            if (visit.Node is not RangeVar { Schemaname.Length: > 0 } table)
            {
                return NodeEdit.Keep;
            }

            var source = scope.Find(table.Schemaname, table.Relname);
            var projection = source is null ? null : Project(table, source);
            if (projection is null)
            {
                failed = true;
                return NodeEdit.Keep;
            }

            replaced++;
            return NodeEdit.ReplaceWith(projection);
        });

        if (failed || replaced != expected || !tree.Deparse().TryGetValue(out var statement, out _))
        {
            return null;
        }

        return RepresentsSameTree(statement!, tree) ? statement : null;
    }

    private static IEnumerable<RangeVar> QualifiedTables(ParseResult tree) =>
        tree.Walk().Select(visit => visit.Node).OfType<RangeVar>().Where(table => table.Schemaname.Length > 0);

    private static RangeSubselect? Project(RangeVar table, ScopeObject source)
    {
        var alias = table.Alias?.Aliasname is { Length: > 0 } given ? given : table.Relname;
        var columns = string.Join(", ", source.AllowedColumns.Select(c => PgIdentifier.Quote(c.Name)));
        var only = table.Inh ? string.Empty : "ONLY ";
        var template = string.Create(
            CultureInfo.InvariantCulture,
            $"SELECT 1 FROM (SELECT {columns} FROM {only}{PgIdentifier.Quote(source.Schema)}.{PgIdentifier.Quote(source.Name)}) AS {PgIdentifier.Quote(alias)}");

        return Parser.Parse(template).TryGetValue(out var parsed, out _)
            ? parsed!.Stmts[0].Stmt.SelectStmt.FromClause[0].RangeSubselect
            : null;
    }

    private static bool RepresentsSameTree(string statement, ParseResult validated) =>
        Parser.Parse(statement).TryGetValue(out var written, out _)
        && written!.Stmts.Count == 1
        && written.Stmts[0].Stmt.NodeCase == Node.NodeOneofCase.SelectStmt
        && written.EqualsIgnoringLocations(validated);
}
