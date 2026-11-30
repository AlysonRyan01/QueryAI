using PgSqlParser;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Querying.Models;
using QueryAI.Infrastructure.Databases.Models;
using QueryAI.Infrastructure.Databases.Policies;

namespace QueryAI.Infrastructure.Databases.Services;

internal static class PostgreSqlColumnRules
{
    public static Rejection? Check(ParseResult tree, ExecutionScope scope)
    {
        var bindings = CollectBindings(tree, scope);
        if (bindings.Values.Any(binding => binding.DirectTables.Count > 1))
        {
            return Rejections.Unsupported("Usar o mesmo nome ou apelido para tabelas diferentes");
        }

        var restricted = bindings.Values
            .SelectMany(binding => binding.DirectTables)
            .Where(table => table.HasExcludedColumns)
            .Distinct()
            .ToList();

        foreach (var visit in tree.Walk())
        {
            var rejection = visit.Node switch
            {
                ColumnRef column => CheckReference(column, bindings, restricted),
                JoinExpr join => CheckJoin(join, scope),
                _ => null,
            };
            if (rejection is not null)
            {
                return rejection;
            }
        }

        return null;
    }

    private static Dictionary<string, NameBinding> CollectBindings(ParseResult tree, ExecutionScope scope)
    {
        var bindings = new Dictionary<string, NameBinding>(StringComparer.Ordinal);

        NameBinding Bind(string name)
        {
            if (!bindings.TryGetValue(name, out var binding))
            {
                bindings[name] = binding = new NameBinding();
            }

            return binding;
        }

        foreach (var node in tree.Walk().Select(visit => visit.Node))
        {
            switch (node)
            {
                case RangeVar table:
                    var name = table.Alias?.Aliasname is { Length: > 0 } alias ? alias : table.Relname;
                    if (table.Schemaname.Length > 0 && scope.Find(table.Schemaname, table.Relname) is { } source)
                    {
                        Bind(name).DirectTables.Add(source);
                        Bind(name).Tables.Add(source);
                    }
                    else
                    {
                        Bind(name).HasOtherSource = true;
                    }

                    break;
                case RangeSubselect { Alias.Aliasname.Length: > 0 } subquery:
                    Bind(subquery.Alias.Aliasname).HasOtherSource = true;
                    break;
                case JoinExpr join:
                    foreach (var joinAlias in new[] { join.Alias?.Aliasname, join.JoinUsingAlias?.Aliasname })
                    {
                        if (!string.IsNullOrEmpty(joinAlias))
                        {
                            Bind(joinAlias).Tables.UnionWith(TablesUnder(join, scope));
                        }
                    }

                    break;
            }
        }

        return bindings;
    }

    private static IEnumerable<ScopeObject> TablesUnder(JoinExpr join, ExecutionScope scope) =>
        join.Descendants<RangeVar>()
            .Where(table => table.Schemaname.Length > 0)
            .Select(table => scope.Find(table.Schemaname, table.Relname))
            .OfType<ScopeObject>();

    private static Rejection? CheckReference(
        ColumnRef column, Dictionary<string, NameBinding> bindings, List<ScopeObject> restricted)
    {
        if (column.Fields.Count > 2)
        {
            return Rejections.Unsupported("Referência no formato schema.tabela.coluna (use um apelido)");
        }

        var last = column.Fields[^1];
        var isStar = last.NodeCase == Node.NodeOneofCase.AStar;
        if (column.Fields.Count == 1)
        {
            return isStar
                ? FirstBlocked(restricted)
                : CheckUnqualified(last.String.Sval, bindings, restricted);
        }

        var qualifier = column.Fields[0].String.Sval;
        var binding = bindings.GetValueOrDefault(qualifier);
        if (isStar)
        {
            return binding is null ? null : FirstBlocked(binding.Tables.Where(t => t.HasExcludedColumns));
        }

        return CheckQualified(qualifier, last.String.Sval, binding, restricted);
    }

    private static Rejection? CheckUnqualified(
        string name, Dictionary<string, NameBinding> bindings, List<ScopeObject> restricted)
    {
        if (bindings.TryGetValue(name, out var wholeRow)
            && FirstBlocked(wholeRow.Tables.Where(t => t.HasExcludedColumns)) is { } rejection)
        {
            return rejection;
        }

        return Blocked(restricted, name);
    }

    private static Rejection? CheckQualified(
        string qualifier, string name, NameBinding? binding, List<ScopeObject> restricted)
    {
        var holders = binding?.Tables.Where(t => t.Columns.Any(c => c.Name == name)).ToList() ?? [];
        var isSurelyColumn = holders.Count > 0 && binding is { HasOtherSource: false };
        if (!isSurelyColumn && PostgreSqlRecordFunctions.IsNotAllowed(name))
        {
            return Rejections.FunctionNotAllowed(name);
        }

        if (binding is null || binding.Tables.Count == 0)
        {
            return Blocked(restricted, name);
        }

        if (Blocked(holders, name) is { } blocked)
        {
            return blocked;
        }

        if (holders.Count > 0)
        {
            return null;
        }

        return binding.HasOtherSource
            ? Blocked(restricted, name)
            : Rejections.ItemNotInStructure($"{qualifier}.{name}");
    }

    private static Rejection? CheckJoin(JoinExpr join, ExecutionScope scope)
    {
        if (!join.IsNatural && join.UsingClause.Count == 0)
        {
            return null;
        }

        var restricted = TablesUnder(join, scope).Where(t => t.HasExcludedColumns).ToList();
        if (join.IsNatural)
        {
            return FirstBlocked(restricted);
        }

        return join.UsingClause
            .Select(column => Blocked(restricted, column.String.Sval))
            .FirstOrDefault(rejection => rejection is not null);
    }

    private static Rejection? FirstBlocked(IEnumerable<ScopeObject> tables) =>
        tables
            .SelectMany(t => t.Columns.Where(c => c.IsExcluded).Select(c => $"{t.FullName}.{c.Name}"))
            .Select(Rejections.ColumnBlocked)
            .FirstOrDefault();

    private static Rejection? Blocked(IEnumerable<ScopeObject> tables, string columnName) =>
        tables
            .Where(t => t.Columns.Any(c => c.IsExcluded && c.Name == columnName))
            .Select(t => Rejections.ColumnBlocked($"{t.FullName}.{columnName}"))
            .FirstOrDefault();
}
