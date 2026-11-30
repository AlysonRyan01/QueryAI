using System.Text.Json;
using QueryAI.Application.Abstractions.Ai.Models;

namespace QueryAI.Application.Questions.Policies;

public static class DescribeTablesTool
{
    public const string Name = "describe_tables";
    public const int MaxTablesPerCall = 20;

    private const string ParametersSchema =
        """
        {
          "type": "object",
          "properties": {
            "tables": { "type": "array", "items": { "type": "string" }, "minItems": 1, "maxItems": 20 }
          },
          "required": ["tables"],
          "additionalProperties": false
        }
        """;

    public static readonly AiToolDefinition Definition =
        new(Name, "Returns the columns of the listed tables or views.", ParametersSchema);

    public static IReadOnlyList<string>? ReadNames(string arguments)
    {
        try
        {
            using var document = JsonDocument.Parse(arguments);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || root.EnumerateObject().Count() != 1
                || !root.TryGetProperty("tables", out var tables)
                || tables.ValueKind != JsonValueKind.Array
                || tables.GetArrayLength() is 0 or > MaxTablesPerCall
                || tables.EnumerateArray().Any(t => t.ValueKind != JsonValueKind.String))
            {
                return null;
            }

            return tables.EnumerateArray().Select(t => t.GetString()!).ToList();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }
}
