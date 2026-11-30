using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Models;
using QueryAI.Infrastructure.Ai.Services;
using QueryAI.Infrastructure.Ai.Settings;

namespace QueryAI.Infrastructure.Tests.Ai;

public sealed class OpenRouterChatClientTests : IDisposable
{
    private const string Key = "sk-or-chave-de-teste";
    private readonly FakeHttpMessageHandler _handler = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private OpenRouterChatClient Client(string? key = Key, bool allowDataCollection = false) => new(
        new FakeHttpClientFactory(_handler),
        Options.Create(new OpenRouterSettings
        {
            ApiKey = key,
            BaseUrl = "https://provedor.test/api/v1",
            AllowDataCollection = allowDataCollection,
        }),
        NullLogger<OpenRouterChatClient>.Instance);

    private static AiChatRequest Request(
        IReadOnlyList<AiToolDefinition>? tools = null, string? required = null, AiResponseSchema? schema = null) =>
        new(
            "provedor/modelo",
            [AiMessage.System("instrucoes"), AiMessage.User("pergunta")],
            tools ?? [],
            required,
            schema,
            1234);

    private static AiToolDefinition Tool => new("describe_tables", "Describes.", """{"type":"object"}""");

    private async Task<JsonElement> SentAsync(AiChatRequest request, bool allowDataCollection = false)
    {
        _handler.Respond = () => FakeHttpMessageHandler.Stream(Sse.Content("ok") + Sse.Done);
        await Client(allowDataCollection: allowDataCollection).CompleteAsync(request, Ct);
        return JsonDocument.Parse(_handler.Requests[^1].Body).RootElement;
    }

    private async Task<AiProviderException> FailAsync(Func<HttpResponseMessage> response)
    {
        _handler.Respond = response;
        var exception = await Should.ThrowAsync<AiProviderException>(() => Client().CompleteAsync(Request(), Ct));
        _handler.Requests.Count.ShouldBe(1);
        return exception;
    }

    public void Dispose() => _handler.Dispose();

    [Fact]
    public async Task The_request_streams_denies_data_collection_and_limits_the_output()
    {
        var body = await SentAsync(Request());

        var sent = _handler.Requests.ShouldHaveSingleItem();
        sent.Method.ShouldBe(HttpMethod.Post);
        sent.Address.ToString().ShouldBe("https://provedor.test/api/v1/chat/completions");
        sent.Headers["Authorization"].ShouldBe("Bearer " + Key);
        sent.Headers.Keys.Where(k => k != "Content-Length")
            .ShouldBe(["Authorization", "Content-Type"], ignoreOrder: true);
        body.EnumerateObject().Select(p => p.Name)
            .ShouldBe(["model", "stream", "max_completion_tokens", "provider", "messages"], ignoreOrder: true);
        body.GetProperty("model").GetString().ShouldBe("provedor/modelo");
        body.GetProperty("stream").GetBoolean().ShouldBeTrue();
        body.GetProperty("max_completion_tokens").GetInt32().ShouldBe(1234);
        body.GetProperty("provider").GetProperty("data_collection").GetString().ShouldBe("deny");
        body.GetProperty("provider").GetProperty("require_parameters").GetBoolean().ShouldBeTrue();
        body.GetProperty("messages")[0].GetProperty("role").GetString().ShouldBe("system");
        body.GetProperty("messages")[1].GetProperty("content").GetString().ShouldBe("pergunta");
    }

    [Fact]
    public async Task Data_collection_is_allowed_only_by_configuration()
    {
        var body = await SentAsync(Request(), allowDataCollection: true);

        body.GetProperty("provider").GetProperty("data_collection").GetString().ShouldBe("allow");
        Client(allowDataCollection: true).AllowsDataCollection.ShouldBeTrue();
        Client().AllowsDataCollection.ShouldBeFalse();
    }

    [Fact]
    public async Task Tools_are_sent_with_a_forced_or_free_choice()
    {
        var forced = await SentAsync(Request([Tool], "describe_tables"));
        var free = await SentAsync(Request([Tool]));

        forced.GetProperty("tools")[0].GetProperty("type").GetString().ShouldBe("function");
        forced.GetProperty("tools")[0].GetProperty("function").GetProperty("name").GetString()
            .ShouldBe("describe_tables");
        forced.GetProperty("tools")[0].GetProperty("function").GetProperty("parameters").GetProperty("type")
            .GetString().ShouldBe("object");
        forced.GetProperty("tool_choice").GetProperty("function").GetProperty("name").GetString()
            .ShouldBe("describe_tables");
        free.GetProperty("tool_choice").GetString().ShouldBe("auto");
        free.TryGetProperty("response_format", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task A_schema_becomes_a_strict_response_format()
    {
        var body = await SentAsync(Request(schema: new AiResponseSchema("sql_answer", """{"type":"object"}""")));

        var format = body.GetProperty("response_format");
        format.GetProperty("type").GetString().ShouldBe("json_schema");
        format.GetProperty("json_schema").GetProperty("name").GetString().ShouldBe("sql_answer");
        format.GetProperty("json_schema").GetProperty("strict").GetBoolean().ShouldBeTrue();
        body.TryGetProperty("tools", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task Tool_calls_and_results_are_sent_back_in_the_conversation()
    {
        var call = new AiToolCall("c1", "describe_tables", "{}");
        var request = Request() with
        {
            Messages = [AiMessage.Assistant(null, [call]), AiMessage.Tool("c1", "{\"tables\":[]}")],
        };

        var messages = (await SentAsync(request)).GetProperty("messages");

        messages[0].GetProperty("role").GetString().ShouldBe("assistant");
        messages[0].GetProperty("content").ValueKind.ShouldBe(JsonValueKind.Null);
        messages[0].GetProperty("tool_calls")[0].GetProperty("function").GetProperty("arguments").GetString()
            .ShouldBe("{}");
        messages[1].GetProperty("role").GetString().ShouldBe("tool");
        messages[1].GetProperty("tool_call_id").GetString().ShouldBe("c1");
    }

    [Fact]
    public async Task The_stream_is_assembled_ignoring_comments_and_reading_the_usage()
    {
        _handler.Respond = () => FakeHttpMessageHandler.Stream(
            ": OPENROUTER PROCESSING\n\n"
            + Sse.Data(new { choices = new[] { new { delta = new { reasoning = "pensando" } } } })
            + Sse.Content("Olá, ")
            + ": OPENROUTER PROCESSING\n\n"
            + Sse.Content("mundo")
            + Sse.ToolCall(0, "c1", "describe_tables", string.Empty)
            + Sse.ToolCall(0, null, null, "{\"tables\":")
            + Sse.ToolCall(1, "c2", "describe_tables", "{}")
            + Sse.ToolCall(0, null, null, "[]}")
            + Sse.Finish("tool_calls")
            + Sse.Usage(11, 7, 0.00012m)
            + Sse.Done);

        var completion = await Client().CompleteAsync(Request(), Ct);

        completion.Content.ShouldBe("Olá, mundo");
        completion.ToolCalls.ShouldBe(
        [
            new AiToolCall("c1", "describe_tables", "{\"tables\":[]}"),
            new AiToolCall("c2", "describe_tables", "{}"),
        ]);
        completion.Usage.ShouldBe(new QuestionUsage(11, 7, 0.00012m));
    }

    [Theory]
    [InlineData(401, "{}", QuestionStatus.ProviderFailed, QuestionFailureCode.KeyRejected)]
    [InlineData(402, "{}", QuestionStatus.ProviderFailed, QuestionFailureCode.NoCredits)]
    [InlineData(403, "{}", QuestionStatus.ProviderFailed, QuestionFailureCode.ContentBlocked)]
    [InlineData(404, """{"error":{"code":404,"metadata":{"failed_routing_step":"x"}}}""", QuestionStatus.ProviderFailed, QuestionFailureCode.NoCompliantProvider)]
    [InlineData(404, """{"error":{"code":404,"message":"no model"}}""", QuestionStatus.ProviderFailed, QuestionFailureCode.ModelUnavailable)]
    [InlineData(502, "not json", QuestionStatus.ProviderFailed, QuestionFailureCode.ModelUnavailable)]
    [InlineData(503, "{}", QuestionStatus.ProviderFailed, QuestionFailureCode.NoCompliantProvider)]
    [InlineData(408, "{}", QuestionStatus.TimedOut, null)]
    [InlineData(504, "{}", QuestionStatus.TimedOut, null)]
    [InlineData(524, "{}", QuestionStatus.TimedOut, null)]
    [InlineData(500, "{}", QuestionStatus.ProviderFailed, QuestionFailureCode.ProviderError)]
    [InlineData(302, "", QuestionStatus.ProviderFailed, QuestionFailureCode.ProviderError)]
    public async Task Error_statuses_are_translated(
        int status, string body, QuestionStatus expected, QuestionFailureCode? code)
    {
        var exception = await FailAsync(() => FakeHttpMessageHandler.Json((HttpStatusCode)status, body));

        exception.Status.ShouldBe(expected);
        exception.FailureCode.ShouldBe(code);
        exception.Message.ShouldNotContain("no model");
    }

    [Fact]
    public async Task A_rate_limit_keeps_the_suggested_wait()
    {
        var exception = await FailAsync(() =>
        {
            var response = FakeHttpMessageHandler.Json(HttpStatusCode.TooManyRequests, "{}");
            response.Headers.RetryAfter = new(TimeSpan.FromSeconds(42));
            return response;
        });

        exception.FailureCode.ShouldBe(QuestionFailureCode.ProviderRateLimited);
        exception.RetryAfter.ShouldBe(TimeSpan.FromSeconds(42));
    }

    [Fact]
    public async Task An_error_inside_a_successful_response_is_a_failure()
    {
        var asJson = await FailAsync(() => FakeHttpMessageHandler.Json(
            HttpStatusCode.OK, """{"error":{"code":402,"message":"x"}}"""));
        _handler.Requests.Clear();
        var inChunk = await FailAsync(() => FakeHttpMessageHandler.Stream(
            Sse.Content("a")
            + Sse.Data(new { error = new { code = 502, message = "x" }, usage = new { prompt_tokens = 3 } })
            + Sse.Done));
        _handler.Requests.Clear();
        var inChoice = await FailAsync(() => FakeHttpMessageHandler.Stream(
            Sse.Data(new { choices = new[] { new { error = new { code = "server_error" } } } }) + Sse.Done));

        asJson.FailureCode.ShouldBe(QuestionFailureCode.NoCredits);
        inChunk.FailureCode.ShouldBe(QuestionFailureCode.ModelUnavailable);
        inChunk.Usage.InputTokens.ShouldBe(3);
        inChoice.FailureCode.ShouldBe(QuestionFailureCode.ProviderError);
    }

    [Theory]
    [InlineData("length", QuestionStatus.InvalidResponse, QuestionFailureCode.IncompleteAnswer)]
    [InlineData("error", QuestionStatus.ProviderFailed, QuestionFailureCode.ProviderError)]
    [InlineData("content_filter", QuestionStatus.ProviderFailed, QuestionFailureCode.ContentBlocked)]
    public async Task Bad_finish_reasons_fail_keeping_the_usage(
        string reason, QuestionStatus expected, QuestionFailureCode code)
    {
        var exception = await FailAsync(() => FakeHttpMessageHandler.Stream(
            Sse.Content("meio") + Sse.Finish(reason) + Sse.Usage(5, 9, 0m) + Sse.Done));

        exception.Status.ShouldBe(expected);
        exception.FailureCode.ShouldBe(code);
        exception.Usage.OutputTokens.ShouldBe(9);
    }

    [Fact]
    public async Task A_stream_without_the_end_mark_is_a_failure()
    {
        var exception = await FailAsync(() => FakeHttpMessageHandler.Stream(Sse.Content("cortado")));

        exception.FailureCode.ShouldBe(QuestionFailureCode.ProviderError);
    }

    [Theory]
    [InlineData("data: {quebrado\n\n")]
    [InlineData("data: [1, 2]\n\n")]
    [InlineData("data: {\"choices\":[{\"delta\":{\"tool_calls\":[{\"index\":1.5}]}}]}\n\n")]
    [InlineData("data: {\"choices\":[{\"delta\":{\"tool_calls\":[{\"index\":99999999999}]}}]}\n\n")]
    [InlineData("data: {\"choices\":[{\"delta\":{\"tool_calls\":[{\"index\":\"0\"}]}}]}\n\n")]
    [InlineData("data: {\"choices\":[{\"delta\":{\"content\":\"\\ud800\"}}]}\n\n")]
    [InlineData("data: {\"choices\":[7]}\n\n")]
    public async Task A_malformed_chunk_is_an_unexpected_format(string body)
    {
        var exception = await FailAsync(() => FakeHttpMessageHandler.Stream(body + Sse.Done));

        exception.Status.ShouldBe(QuestionStatus.InvalidResponse);
        exception.FailureCode.ShouldBe(QuestionFailureCode.UnexpectedFormat);
    }

    [Fact]
    public async Task An_answer_longer_than_the_limit_is_refused()
    {
        var piece = Sse.Content(new string('a', 40_000));

        var exception = await FailAsync(
            () => FakeHttpMessageHandler.Stream(piece + piece + piece + Sse.Done));

        exception.FailureCode.ShouldBe(QuestionFailureCode.UnexpectedFormat);
    }

    [Fact]
    public async Task An_endless_line_is_refused()
    {
        var exception = await FailAsync(
            () => FakeHttpMessageHandler.Stream("data: " + new string('a', 21_000_000)));

        exception.FailureCode.ShouldBe(QuestionFailureCode.UnexpectedFormat);
    }

    [Fact]
    public async Task A_network_failure_is_a_provider_failure()
    {
        var exception = await FailAsync(() => throw new HttpRequestException("falha"));

        exception.FailureCode.ShouldBe(QuestionFailureCode.ProviderError);
    }

    [Fact]
    public async Task Cancelling_aborts_the_reading()
    {
        var stream = new HangingStream();
        _handler.Hanging = stream;
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);

        var call = Client().CompleteAsync(Request(), cancellation.Token);
        await stream.Reading.Task.WaitAsync(TimeSpan.FromSeconds(5), Ct);
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => call);
        stream.Disposed.ShouldBeTrue();
    }

    [Fact]
    public async Task Without_a_key_nothing_is_sent()
    {
        var client = Client(key: null);

        client.IsConfigured.ShouldBeFalse();
        await Should.ThrowAsync<InvalidOperationException>(() => client.CompleteAsync(Request(), Ct));
        _handler.Requests.ShouldBeEmpty();
    }
}
