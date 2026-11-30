using QueryAI.Domain.AiModels.Entities;

namespace QueryAI.Application.AiModels.Dtos;

public sealed record AiModelDto(Guid Id, string ModelId, string Name, bool IsDefault, bool StructuredOutput)
{
    public static AiModelDto From(AiModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new AiModelDto(model.Id, model.ModelId, model.Name, model.IsDefault, model.StructuredOutput);
    }
}
