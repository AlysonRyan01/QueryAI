namespace QueryAI.Domain.Querying.Models;

public sealed record ValidatedStatement(string Statement, IReadOnlyList<ScopeObject> ReferencedObjects);
