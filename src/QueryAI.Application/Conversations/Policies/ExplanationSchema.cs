using System.Text.Json;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Application.Questions.Policies;
using QueryAI.Domain.Conversations.Entities;

namespace QueryAI.Application.Conversations.Policies;

public static class ExplanationSchema
{
    private const string Schema =
        """
        {
          "type": "object",
          "properties": { "explanation": { "type": "string" } },
          "required": ["explanation"],
          "additionalProperties": false
        }
        """;

    public static readonly AiResponseSchema Definition = new("explanation_answer", Schema);

    public static string? Read(string content, bool allowFence)
    {
        ArgumentNullException.ThrowIfNull(content);
        var text = allowFence ? CodeFence.Remove(content) : content;
        try
        {
            using var document = JsonDocument.Parse(
                text, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || root.EnumerateObject().Count() != 1
                || !root.TryGetProperty("explanation", out var explanation)
                || explanation.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            var answer = explanation.GetString()!.Trim();
            return answer.Length == 0 ? null : Shorten(answer);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static string Shorten(string text)
    {
        const int limit = ConversationExchange.ExplanationMaxLength;
        if (text.Length <= limit)
        {
            return text;
        }

        return text[..(char.IsHighSurrogate(text[limit - 1]) ? limit - 1 : limit)].TrimEnd();
    }
}
