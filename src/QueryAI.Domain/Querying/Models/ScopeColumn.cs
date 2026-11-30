namespace QueryAI.Domain.Querying.Models;

public sealed record ScopeColumn(string Name, string DataType, int Ordinal, bool IsExcluded);
