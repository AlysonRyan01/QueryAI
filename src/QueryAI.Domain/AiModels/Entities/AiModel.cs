using QueryAI.Domain.Common.Entities;

namespace QueryAI.Domain.AiModels.Entities;

public sealed class AiModel : Entity
{
    public const int ModelIdMaxLength = 200;
    public const int NameMaxLength = 200;
    public const int MaxListed = 20;

    private AiModel()
    {
        ModelId = string.Empty;
        Name = string.Empty;
    }

    public string ModelId { get; private set; }

    public string Name { get; private set; }

    public bool StructuredOutput { get; private set; }

    public bool IsDefault { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static AiModel Create(
        string modelId, string name, bool structuredOutput, bool isDefault, DateTimeOffset now)
    {
        if (!IsValidModelId(modelId))
        {
            throw new ArgumentException("The model identifier is not valid.", nameof(modelId));
        }

        var label = string.IsNullOrWhiteSpace(name) ? modelId : name.Trim();
        return new AiModel
        {
            ModelId = modelId,
            Name = label.Length <= NameMaxLength ? label : label[..NameMaxLength],
            StructuredOutput = structuredOutput,
            IsDefault = isDefault,
            CreatedAtUtc = now,
        };
    }

    public static bool IsValidModelId(string? modelId)
    {
        if (modelId is null || modelId.Length > ModelIdMaxLength || modelId.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
        {
            return false;
        }

        var separator = modelId.IndexOf('/', StringComparison.Ordinal);
        return separator > 0 && separator < modelId.Length - 1;
    }

    public void MarkDefault() => IsDefault = true;

    public void ClearDefault() => IsDefault = false;
}
