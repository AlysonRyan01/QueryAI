using System.Text.Json;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Application.Questions.Models;
using QueryAI.Domain.Querying.Entities;

namespace QueryAI.Application.Questions.Policies;

public static class SqlAnswerSchema
{
    private const string Schema =
        """
        {
          "type": "object",
          "properties": {
            "outcome": { "type": "string", "enum": ["sql", "unanswerable"] },
            "sql": { "type": ["string", "null"] },
            "explanation": { "type": ["string", "null"] }
          },
          "required": ["outcome", "sql", "explanation"],
          "additionalProperties": false
        }
        """;

    private const string OutcomeList = "[\"sql\", \"unanswerable\"]";
    private const string ChatOutcomeList = "[\"sql\", \"unanswerable\", \"off_topic\"]";

    public static readonly AiResponseSchema Definition = new("sql_answer", Schema);

    public static readonly AiResponseSchema ChatDefinition =
        new("sql_answer", Schema.Replace(OutcomeList, ChatOutcomeList, StringComparison.Ordinal));

    public static SqlAnswer? Read(string content, bool allowFence, bool allowOffTopic = false)
    {
        ArgumentNullException.ThrowIfNull(content);
        var text = allowFence ? CodeFence.Remove(content) : content;
        try
        {
            using var document = JsonDocument.Parse(
                text, new JsonDocumentOptions { AllowDuplicateProperties = false });
            return Interpret(document.RootElement, allowOffTopic);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static SqlAnswer? Interpret(JsonElement root, bool allowOffTopic)
    {
        if (root.ValueKind != JsonValueKind.Object
            || root.EnumerateObject().Count() != 3
            || !root.TryGetProperty("outcome", out var outcome)
            || outcome.ValueKind != JsonValueKind.String
            || !root.TryGetProperty("sql", out var sql)
            || !root.TryGetProperty("explanation", out var explanation)
            || !IsTextOrNull(sql)
            || !IsTextOrNull(explanation))
        {
            return null;
        }

        var statement = sql.GetString()?.Trim();
        var reason = explanation.GetString()?.Trim();
        return outcome.GetString() switch
        {
            "sql" when statement is { Length: > 0 and <= QueryRecord.StatementMaxLength } =>
                new SqlAnswer(statement, null),
            "unanswerable" when !string.IsNullOrEmpty(reason) => new SqlAnswer(null, reason),
            "off_topic" when allowOffTopic => new SqlAnswer(null, null, OffTopic: true),
            _ => null,
        };
    }

    private static bool IsTextOrNull(JsonElement element) =>
        element.ValueKind is JsonValueKind.String or JsonValueKind.Null;
}
