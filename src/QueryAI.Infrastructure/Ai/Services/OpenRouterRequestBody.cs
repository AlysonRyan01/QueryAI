using System.Text.Json.Nodes;
using QueryAI.Application.Abstractions.Ai.Enums;
using QueryAI.Application.Abstractions.Ai.Models;

namespace QueryAI.Infrastructure.Ai.Services;

internal static class OpenRouterRequestBody
{
    public static string Write(AiChatRequest request, bool allowDataCollection)
    {
        var body = new JsonObject
        {
            ["model"] = request.ModelId,
            ["stream"] = true,
            ["max_completion_tokens"] = request.MaxOutputTokens,
            ["provider"] = new JsonObject
            {
                ["data_collection"] = allowDataCollection ? "allow" : "deny",
                ["require_parameters"] = true,
            },
            ["messages"] = new JsonArray(request.Messages.Select(Message).ToArray<JsonNode?>()),
        };

        if (request.Tools.Count > 0)
        {
            body["tools"] = new JsonArray(request.Tools.Select(Tool).ToArray<JsonNode?>());
            body["tool_choice"] = request.RequiredToolName is { } required
                ? new JsonObject
                {
                    ["type"] = "function",
                    ["function"] = new JsonObject { ["name"] = required },
                }
                : JsonValue.Create("auto");
        }

        if (request.ResponseSchema is { } schema)
        {
            body["response_format"] = new JsonObject
            {
                ["type"] = "json_schema",
                ["json_schema"] = new JsonObject
                {
                    ["name"] = schema.Name,
                    ["strict"] = true,
                    ["schema"] = JsonNode.Parse(schema.Schema),
                },
            };
        }

        return body.ToJsonString();
    }

    private static JsonObject Message(AiMessage message)
    {
        var node = new JsonObject
        {
            ["role"] = message.Role switch
            {
                AiMessageRole.System => "system",
                AiMessageRole.User => "user",
                AiMessageRole.Assistant => "assistant",
                AiMessageRole.Tool => "tool",
                _ => throw new ArgumentOutOfRangeException(nameof(message)),
            },
            ["content"] = string.IsNullOrEmpty(message.Content) && message.ToolCalls.Count > 0
                ? null
                : message.Content,
        };

        if (message.ToolCalls.Count > 0)
        {
            node["tool_calls"] = new JsonArray(message.ToolCalls.Select(call => (JsonNode?)new JsonObject
            {
                ["id"] = call.Id,
                ["type"] = "function",
                ["function"] = new JsonObject { ["name"] = call.Name, ["arguments"] = call.Arguments },
            }).ToArray());
        }

        if (message.ToolCallId is { } toolCallId)
        {
            node["tool_call_id"] = toolCallId;
        }

        return node;
    }

    private static JsonObject Tool(AiToolDefinition tool) => new()
    {
        ["type"] = "function",
        ["function"] = new JsonObject
        {
            ["name"] = tool.Name,
            ["description"] = tool.Description,
            ["parameters"] = JsonNode.Parse(tool.ParametersSchema),
        },
    };
}
