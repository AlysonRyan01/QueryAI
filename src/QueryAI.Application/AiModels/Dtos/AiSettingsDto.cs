namespace QueryAI.Application.AiModels.Dtos;

public sealed record AiSettingsDto(
    bool Configured, bool DataCollectionAllowed, IReadOnlyList<AiModelDto> Models, AiLimitsDto Limits);
