using QueryAI.Application.Abstractions.Ai.Enums;

namespace QueryAI.Application.Abstractions.Ai.Models;

public sealed record AiMessage(
    AiMessageRole Role, string? Content, IReadOnlyList<AiToolCall> ToolCalls, string? ToolCallId)
{
    public static AiMessage System(string content) => new(AiMessageRole.System, content, [], null);

    public static AiMessage User(string content) => new(AiMessageRole.User, content, [], null);

    public static AiMessage Assistant(string? content, IReadOnlyList<AiToolCall> toolCalls) =>
        new(AiMessageRole.Assistant, content, toolCalls, null);

    public static AiMessage Tool(string toolCallId, string content) =>
        new(AiMessageRole.Tool, content, [], toolCallId);
}
