using System.Text.Json;

namespace QueryAI.Infrastructure.Tests.Ai;

internal static class Sse
{
    public const string Done = "data: [DONE]\n\n";

    public static string Data(object chunk) => "data: " + JsonSerializer.Serialize(chunk) + "\n\n";

    public static string Content(string text) =>
        Data(new { choices = new[] { new { index = 0, delta = new { content = text } } } });

    public static string Finish(string reason) =>
        Data(new { choices = new[] { new { index = 0, delta = new { }, finish_reason = reason } } });

    public static string Usage(int prompt, int completion, decimal cost) => Data(new
    {
        choices = new[] { new { index = 0, delta = new { }, finish_reason = "stop" } },
        usage = new { prompt_tokens = prompt, completion_tokens = completion, cost },
    });

    public static string ToolCall(int index, string? id, string? name, string arguments) => Data(new
    {
        choices = new[]
        {
            new
            {
                index = 0,
                delta = new { tool_calls = new[] { new { index, id, function = new { name, arguments } } } },
            },
        },
    });
}
