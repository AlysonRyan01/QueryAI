using QueryAI.Domain.Structures.Enums;

namespace QueryAI.Domain.Structures.Models;

public sealed record ObservedObject(
    string Schema,
    string Name,
    DatabaseObjectKind Kind,
    IReadOnlyList<ObservedColumn> Columns);
