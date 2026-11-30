namespace QueryAI.Infrastructure.Databases.Policies;

internal static class PostgreSqlAllowedNodes
{
    private static readonly HashSet<string> Names = new(StringComparer.Ordinal)
    {
        "RawStmt", "SelectStmt", "ResTarget", "ColumnRef", "String", "A_Star", "A_Const", "Integer", "Float",
        "Boolean", "BitString", "A_Expr", "BoolExpr", "NullTest", "BooleanTest", "CaseExpr", "CaseWhen",
        "CoalesceExpr", "MinMaxExpr", "SQLValueFunction", "FuncCall", "WithClause", "CommonTableExpr", "JoinExpr",
        "RangeVar", "RangeSubselect", "Alias", "List", "SubLink", "RowExpr", "A_ArrayExpr", "A_Indirection",
        "A_Indices", "TypeCast", "TypeName", "CollateClause", "SortBy", "WindowDef", "GroupingSet", "GroupingFunc",
    };

    public static bool Contains(string name) => Names.Contains(name);
}
