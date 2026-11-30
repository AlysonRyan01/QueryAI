using PgSqlParser;
using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Querying.Models;
using QueryAI.Infrastructure.Databases.Policies;

namespace QueryAI.Infrastructure.Databases.Services;

internal sealed class PostgreSqlSqlValidator : ISqlValidator
{
    private const string CatalogSchema = "pg_catalog";

    public DatabaseKind Kind => DatabaseKind.PostgreSql;

    public ValidationResult Validate(string statement, ExecutionScope scope)
    {
        ArgumentNullException.ThrowIfNull(statement);
        ArgumentNullException.ThrowIfNull(scope);

        if (statement.Contains('\0', StringComparison.Ordinal))
        {
            return ValidationResult.Reject(Rejections.InvalidSyntax("caractere nulo no texto."));
        }

        if (!Parser.Parse(statement).TryGetValue(out var tree, out var error))
        {
            return ValidationResult.Reject(Rejections.InvalidSyntax(error?.Message ?? "texto inválido."));
        }

        if (CheckShape(tree!) is { } shape)
        {
            return ValidationResult.Reject(shape);
        }

        var referenced = new Dictionary<string, ScopeObject>(StringComparer.Ordinal);
        foreach (var visit in tree!.Walk())
        {
            if (Check(visit, scope, referenced) is { } rejection)
            {
                return ValidationResult.Reject(rejection);
            }
        }

        if (PostgreSqlColumnRules.Check(tree, scope) is { } columnRejection)
        {
            return ValidationResult.Reject(columnRejection);
        }

        var rewritten = PostgreSqlProjectionRewriter.Rewrite(tree, scope);
        return rewritten is null
            ? ValidationResult.Reject(Rejections.Unsupported("Esta forma de consulta"))
            : ValidationResult.Accept(new ValidatedStatement(rewritten, referenced.Values.ToList()));
    }

    private static Rejection? CheckShape(ParseResult tree)
    {
        if (tree.Stmts.Count == 0)
        {
            return Rejections.EmptyStatement();
        }

        if (tree.Stmts.Count > 1)
        {
            return Rejections.MultipleStatements();
        }

        return tree.Stmts[0].Stmt.NodeCase == Node.NodeOneofCase.SelectStmt ? null : Rejections.NotReadOnly();
    }

    private static Rejection? Check(NodeVisit visit, ExecutionScope scope, Dictionary<string, ScopeObject> referenced) =>
        visit.Node switch
        {
            SelectStmt select => CheckSelect(select),
            CommonTableExpr cte => CheckNamedSubquery(cte),
            ParamRef => Rejections.Unsupported("Parâmetro como $1"),
            RangeFunction => Rejections.Unsupported("Função na cláusula FROM"),
            RangeTableSample => Rejections.Unsupported("TABLESAMPLE"),
            SQLValueFunction value => CheckValueFunction(value),
            FuncCall call => CheckFunction(call),
            TypeName type => CheckType(type),
            A_Expr expression => CheckOperator(expression.Name),
            SubLink subLink => CheckOperator(subLink.OperName),
            SortBy sort => CheckOperator(sort.UseOp),
            A_Indirection indirection => CheckIndirection(indirection),
            RangeVar table => CheckTable(visit, table, scope, referenced),
            var node => PostgreSqlAllowedNodes.Contains(node.Descriptor.Name)
                ? null
                : Rejections.Unsupported($"A construção {node.Descriptor.Name}"),
        };

    private static Rejection? CheckSelect(SelectStmt select) =>
        select.IntoClause is not null || select.LockingClause.Count > 0 ? Rejections.NotReadOnly() : null;

    private static Rejection? CheckNamedSubquery(CommonTableExpr cte)
    {
        if (cte.Ctequery.NodeCase != Node.NodeOneofCase.SelectStmt)
        {
            return Rejections.NotReadOnly();
        }

        return cte.Ctename.StartsWith("pg_", StringComparison.OrdinalIgnoreCase)
            ? Rejections.Unsupported("Nome de subconsulta começando por pg_")
            : null;
    }

    private static Rejection? CheckValueFunction(SQLValueFunction value) => value.Op switch
    {
        SQLValueFunctionOp.SvfopCurrentDate or
        SQLValueFunctionOp.SvfopCurrentTime or
        SQLValueFunctionOp.SvfopCurrentTimeN or
        SQLValueFunctionOp.SvfopCurrentTimestamp or
        SQLValueFunctionOp.SvfopCurrentTimestampN or
        SQLValueFunctionOp.SvfopLocaltime or
        SQLValueFunctionOp.SvfopLocaltimeN or
        SQLValueFunctionOp.SvfopLocaltimestamp or
        SQLValueFunctionOp.SvfopLocaltimestampN => null,
        _ => Rejections.Unsupported("Consulta a dados da sessão, como current_user,"),
    };

    private static Rejection? CheckFunction(FuncCall call)
    {
        var parts = call.Funcname.Select(part => part.String?.Sval ?? string.Empty).ToList();
        var allowed = parts switch
        {
            [var name] => PostgreSqlAllowedFunctions.Contains(name),
            [CatalogSchema, var name] => PostgreSqlAllowedFunctions.Contains(name),
            _ => false,
        };

        return allowed ? null : Rejections.FunctionNotAllowed(string.Join('.', parts));
    }

    private static Rejection? CheckType(TypeName type)
    {
        var parts = type.Names.Select(part => part.String?.Sval ?? string.Empty).ToList();
        var allowed = !type.PctType && !type.Setof && parts switch
        {
            [var name] => PostgreSqlAllowedTypes.Contains(name),
            [CatalogSchema, var name] => PostgreSqlAllowedTypes.Contains(name),
            _ => false,
        };

        return allowed ? null : Rejections.Unsupported($"O tipo {string.Join('.', parts)}");
    }

    private static Rejection? CheckOperator(IEnumerable<Node> name)
    {
        var parts = name.Select(part => part.String?.Sval ?? string.Empty).ToList();
        return parts.Count > 1 && !(parts.Count == 2 && parts[0] == CatalogSchema)
            ? Rejections.Unsupported("Operador de outro schema")
            : null;
    }

    private static Rejection? CheckIndirection(A_Indirection indirection) =>
        indirection.Indirection.All(part => part.NodeCase == Node.NodeOneofCase.AIndices)
            ? null
            : Rejections.Unsupported("Acesso a campo de um registro");

    private static Rejection? CheckTable(
        NodeVisit visit, RangeVar table, ExecutionScope scope, Dictionary<string, ScopeObject> referenced)
    {
        if (table.Catalogname.Length > 0)
        {
            return Rejections.Unsupported("Referência a outro banco de dados");
        }

        if (table.Alias is { Colnames.Count: > 0 })
        {
            return Rejections.Unsupported("Lista de apelidos de colunas em uma tabela");
        }

        if (table.Schemaname.Length == 0)
        {
            return IsVisibleNamedSubquery(visit, table.Relname) ? null : Rejections.SchemaRequired(table.Relname);
        }

        var source = scope.Find(table.Schemaname, table.Relname);
        if (source is null)
        {
            return Rejections.ItemNotInStructure($"{table.Schemaname}.{table.Relname}");
        }

        if (source.IsExcluded || !source.AllowedColumns.Any())
        {
            return Rejections.ObjectBlocked(source.FullName);
        }

        referenced[source.FullName] = source;
        return null;
    }

    private static bool IsVisibleNamedSubquery(NodeVisit visit, string name)
    {
        CommonTableExpr? enclosing = null;
        WithClause? through = null;
        foreach (var ancestor in visit.Ancestors)
        {
            switch (ancestor)
            {
                case CommonTableExpr cte:
                    enclosing = cte;
                    break;
                case WithClause clause:
                    through = clause;
                    break;
                case SelectStmt { WithClause: { } declared }:
                    var candidates = declared.Ctes.Select(c => c.CommonTableExpr);
                    if (ReferenceEquals(through, declared) && !declared.Recursive)
                    {
                        candidates = candidates.TakeWhile(c => !ReferenceEquals(c, enclosing));
                    }

                    if (candidates.Any(c => c.Ctename == name))
                    {
                        return true;
                    }

                    break;
            }
        }

        return false;
    }
}
