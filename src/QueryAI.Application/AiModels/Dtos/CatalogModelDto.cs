using QueryAI.Application.Abstractions.Ai.Models;

namespace QueryAI.Application.AiModels.Dtos;

public sealed record CatalogModelDto(
    string ModelId,
    string Name,
    decimal? InputPricePerMillion,
    decimal? OutputPricePerMillion,
    bool StructuredOutput)
{
    public static CatalogModelDto From(AiCatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new CatalogModelDto(
            model.ModelId,
            model.Name,
            model.InputPricePerMillion,
            model.OutputPricePerMillion,
            model.SupportsStructuredOutput);
    }
}
