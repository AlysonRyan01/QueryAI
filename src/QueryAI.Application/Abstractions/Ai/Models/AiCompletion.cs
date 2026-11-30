using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Abstractions.Ai.Models;

public sealed record AiCompletion(string Content, IReadOnlyList<AiToolCall> ToolCalls, QuestionUsage Usage);
