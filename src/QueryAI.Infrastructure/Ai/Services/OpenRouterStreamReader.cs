using System.Text;
using System.Text.Json;
using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Models;
using QueryAI.Infrastructure.Ai.Models;

namespace QueryAI.Infrastructure.Ai.Services;

internal sealed class OpenRouterStreamReader
{
    private const int MaxStreamCharacters = 20_000_000;
    private const int MaxAnswerCharacters = 100_000;
    private const string DataPrefix = "data:";
    private const string EndMark = "[DONE]";

    private readonly StringBuilder _content = new();
    private readonly SortedDictionary<int, ToolCallAccumulator> _calls = [];
    private QuestionUsage _usage = QuestionUsage.None;
    private string? _badFinishReason;
    private int _answerCharacters;
    private bool _finished;

    public async Task<AiCompletion> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var buffer = new char[8192];
        var line = new StringBuilder();
        var total = 0;
        while (!_finished)
        {
            var read = await reader.ReadAsync(buffer, cancellationToken);
            if (read == 0)
            {
                break;
            }

            total += read;
            if (total > MaxStreamCharacters)
            {
                throw OpenRouterFailures.UnexpectedFormat(_usage);
            }

            for (var index = 0; index < read && !_finished; index++)
            {
                if (buffer[index] != '\n')
                {
                    line.Append(buffer[index]);
                    continue;
                }

                Process(line.ToString().TrimEnd('\r'));
                line.Clear();
            }
        }

        if (!_finished)
        {
            Process(line.ToString().TrimEnd('\r'));
        }

        return Complete();
    }

    private void Process(string line)
    {
        if (!line.StartsWith(DataPrefix, StringComparison.Ordinal))
        {
            return;
        }

        var payload = line[DataPrefix.Length..].Trim();
        if (payload == EndMark)
        {
            _finished = true;
            return;
        }

        try
        {
            using var chunk = JsonDocument.Parse(payload);
            ProcessChunk(chunk.RootElement);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            throw OpenRouterFailures.UnexpectedFormat(_usage);
        }
    }

    private void ProcessChunk(JsonElement chunk)
    {
        if (chunk.ValueKind != JsonValueKind.Object)
        {
            throw OpenRouterFailures.UnexpectedFormat(_usage);
        }

        if (chunk.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
        {
            _usage = ReadUsage(usage);
        }

        if (chunk.TryGetProperty("error", out var error) && error.ValueKind != JsonValueKind.Null)
        {
            throw OpenRouterFailures.FromError(error, _usage);
        }

        if (!chunk.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (var choice in choices.EnumerateArray())
        {
            ProcessChoice(choice);
        }
    }

    private void ProcessChoice(JsonElement choice)
    {
        if (choice.TryGetProperty("error", out var error) && error.ValueKind != JsonValueKind.Null)
        {
            throw OpenRouterFailures.FromError(error, _usage);
        }

        if (Text(choice, "finish_reason") is { } reason && reason is "length" or "error" or "content_filter")
        {
            _badFinishReason ??= reason;
        }

        if (!choice.TryGetProperty("delta", out var delta) || delta.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        if (Text(delta, "content") is { } content)
        {
            Append(_content, content);
        }

        if (delta.TryGetProperty("tool_calls", out var calls) && calls.ValueKind == JsonValueKind.Array)
        {
            foreach (var call in calls.EnumerateArray())
            {
                ProcessToolCall(call);
            }
        }
    }

    private void ProcessToolCall(JsonElement call)
    {
        var index = 0;
        if (call.TryGetProperty("index", out var position)
            && (position.ValueKind != JsonValueKind.Number || !position.TryGetInt32(out index)))
        {
            throw OpenRouterFailures.UnexpectedFormat(_usage);
        }

        if (!_calls.TryGetValue(index, out var accumulator))
        {
            _calls[index] = accumulator = new ToolCallAccumulator();
        }

        accumulator.Id ??= Text(call, "id");
        if (!call.TryGetProperty("function", out var function) || function.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        if (Text(function, "name") is { } name)
        {
            Append(accumulator.Name, name);
        }

        if (Text(function, "arguments") is { } arguments)
        {
            Append(accumulator.Arguments, arguments);
        }
    }

    private void Append(StringBuilder target, string text)
    {
        _answerCharacters += text.Length;
        if (_answerCharacters > MaxAnswerCharacters)
        {
            throw OpenRouterFailures.UnexpectedFormat(_usage);
        }

        target.Append(text);
    }

    private AiCompletion Complete()
    {
        if (!_finished)
        {
            throw OpenRouterFailures.FromStatus(null, usage: _usage);
        }

        switch (_badFinishReason)
        {
            case "length":
                throw new AiProviderException(
                    QuestionStatus.InvalidResponse, QuestionFailureCode.IncompleteAnswer, _usage);
            case "content_filter":
                throw OpenRouterFailures.FromStatus(403, usage: _usage);
            case "error":
                throw OpenRouterFailures.FromStatus(null, usage: _usage);
        }

        if (_calls.Values.Any(c => c.Name.Length == 0))
        {
            throw OpenRouterFailures.UnexpectedFormat(_usage);
        }

        var calls = _calls
            .Select(c => new AiToolCall(c.Value.Id ?? $"call_{c.Key}", c.Value.Name.ToString(), c.Value.Arguments.ToString()))
            .ToList();
        return new AiCompletion(_content.ToString(), calls, _usage);
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static QuestionUsage ReadUsage(JsonElement usage) => new(
        Count(usage, "prompt_tokens"),
        Count(usage, "completion_tokens"),
        usage.TryGetProperty("cost", out var cost) && cost.ValueKind == JsonValueKind.Number
            && cost.TryGetDecimal(out var value) && value is >= 0 and < 1_000_000
                ? value
                : 0m);

    private static int Count(JsonElement usage, string name) =>
        usage.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
        && value.TryGetInt32(out var count) && count is >= 0 and <= 100_000_000
            ? count
            : 0;
}
