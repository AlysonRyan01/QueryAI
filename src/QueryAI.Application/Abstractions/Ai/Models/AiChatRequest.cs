namespace QueryAI.Application.Abstractions.Ai.Models;

public sealed record AiChatRequest(
    string ModelId,
    IReadOnlyList<AiMessage> Messages,
    IReadOnlyList<AiToolDefinition> Tools,
    string? RequiredToolName,
    AiResponseSchema? ResponseSchema,
    int MaxOutputTokens);
