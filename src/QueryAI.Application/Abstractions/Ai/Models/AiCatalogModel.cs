namespace QueryAI.Application.Abstractions.Ai.Models;

public sealed record AiCatalogModel(
    string ModelId,
    string Name,
    decimal? InputPricePerMillion,
    decimal? OutputPricePerMillion,
    bool SupportsTools,
    bool SupportsStructuredOutput);
