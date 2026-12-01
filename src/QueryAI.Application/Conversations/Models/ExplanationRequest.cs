namespace QueryAI.Application.Conversations.Models;

public sealed record ExplanationRequest(
    string Question,
    string Sql,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<string?>> Rows,
    bool Truncated,
    string ModelId,
    bool StructuredOutput);
