using QueryAI.Domain.Querying.Models;

namespace QueryAI.Application.Questions.Models;

public sealed record GenerationInput(
    string Question,
    string ModelId,
    bool StructuredOutput,
    IReadOnlyList<ScopeObject> Objects,
    string DialectRules,
    bool FromChat = false,
    IReadOnlyList<PreviousExchange>? History = null);
