using System.Text.Json;
using QueryAI.Application.Abstractions.Ai.Interfaces;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class FakeAiChatClient : IAiChatClient
{
    private readonly Queue<Func<CancellationToken, Task<AiCompletion>>> _replies = new();

    public static QuestionUsage CallUsage { get; } = new(10, 5, 0.001m);

    public bool IsConfigured { get; set; } = true;

    public bool AllowsDataCollection { get; set; }

    public List<AiChatRequest> Requests { get; } = [];

    public FakeAiChatClient ReplyTables(params string[] tables) =>
        ReplyCall("describe_tables", JsonSerializer.Serialize(new { tables }));

    public FakeAiChatClient ReplyCall(string name, string arguments) => Reply(new AiCompletion(
        string.Empty, [new AiToolCall($"call-{_replies.Count}", name, arguments)], CallUsage));

    public FakeAiChatClient ReplyText(string content) => Reply(new AiCompletion(content, [], CallUsage));

    public FakeAiChatClient ReplySql(string sql) => ReplyText(JsonSerializer.Serialize(
        new { outcome = "sql", sql, explanation = (string?)null }));

    public FakeAiChatClient ReplyExplanation(string explanation) =>
        ReplyText(JsonSerializer.Serialize(new { explanation }));

    public FakeAiChatClient Reply(AiCompletion completion)
    {
        _replies.Enqueue(_ => Task.FromResult(completion));
        return this;
    }

    public FakeAiChatClient Fail(Exception exception)
    {
        _replies.Enqueue(_ => Task.FromException<AiCompletion>(exception));
        return this;
    }

    public FakeAiChatClient Hang()
    {
        _replies.Enqueue(async token =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            throw new InvalidOperationException();
        });
        return this;
    }

    public Action? WhileCalling { get; set; }

    public void Clear() => _replies.Clear();

    public Task<AiCompletion> CompleteAsync(AiChatRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request with { Messages = request.Messages.ToList() });
        WhileCalling?.Invoke();
        return _replies.Dequeue()(cancellationToken);
    }
}
