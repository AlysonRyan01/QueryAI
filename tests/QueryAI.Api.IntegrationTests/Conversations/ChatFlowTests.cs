using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;

namespace QueryAI.Api.IntegrationTests.Conversations;

public sealed class ChatFlowTests(PostgresFixture postgres) : ChatTestBase(postgres)
{
    private Task<long> CountAsync(string source) => MigrationTests.CountAsync(Factory.ConnectionString, source);

    private async Task WaitForAsync(string source)
    {
        for (var attempt = 0; attempt < 100 && await CountAsync(source) == 0; attempt++)
        {
            await Task.Delay(50, Ct);
        }

        (await CountAsync(source)).ShouldBe(1);
    }

    [Fact]
    public async Task A_message_is_answered_in_stages_with_linked_records()
    {
        var events = await StartAsync();

        events.Select(e => e.Name).ShouldBe(["started", "statement", "result", "explanation", "done"]);
        EventData(events, "statement").GetProperty("status").GetString().ShouldBe("Answered");
        EventData(events, "result").GetProperty("status").GetString().ShouldBe("Succeeded");
        EventData(events, "result").GetProperty("rows").GetArrayLength().ShouldBe(2);
        EventData(events, "explanation").GetProperty("text").GetString().ShouldBe("Explicação de teste.");
        EventData(events, "done").GetProperty("status").GetString().ShouldBe("Completed");
        EventData(events, "done").GetProperty("inputTokens").GetInt32().ShouldBe(400);
        (await CountAsync(
            "conversation_exchanges x JOIN question_records q ON q.id = x.question_record_id JOIN query_records e ON e.id = x.query_record_id AND e.question_id = q.id WHERE x.status = 'Completed' AND x.explanation_status = 'Generated' AND q.input_tokens = 400 AND x.cost = q.cost"))
            .ShouldBe(1);
        Provider.ChatRequests.Count.ShouldBe(4);
    }

    [Fact]
    public async Task An_empty_result_is_not_sent_for_explanation()
    {
        Provider.Answer = FakeOpenRouterHandler.SqlAnswer("SELECT c.nome FROM loja.clientes c WHERE c.id < 0");

        var events = await StartAsync();

        EventData(events, "explanation").GetProperty("status").GetString().ShouldBe("NoRows");
        Provider.ExplanationRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Without_a_model_the_refusal_is_part_of_the_conversation()
    {
        await MigrationTests.ScalarAsync(Factory.ConnectionString, "DELETE FROM ai_models");

        var events = await StartAsync();

        EventData(events, "statement").GetProperty("code").GetString().ShouldBe("no_model");
        EventData(events, "done").GetProperty("status").GetString().ShouldBe("Refused");
        Provider.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Cancelling_during_the_explanation_keeps_the_result()
    {
        Provider.HangExplanation = true;
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var request = new HttpRequestMessage(HttpMethod.Post, ConversationsUrl)
        {
            Content = JsonContent.Create(new { connectionId = ConnectionId, question = "clientes" }, options: Json),
        };
        var send = Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation.Token);
        for (var attempt = 0; attempt < 200 && Provider.ExplanationRequests.Count == 0; attempt++)
        {
            await Task.Delay(50, Ct);
        }

        Provider.ExplanationRequests.Count.ShouldBe(1);
        await cancellation.CancelAsync();
        try
        {
            using var response = await send;
        }
        catch (OperationCanceledException)
        {
        }

        await WaitForAsync(
            "conversation_exchanges WHERE status = 'Completed' AND explanation_status = 'Cancelled'");
    }

    [Fact]
    public async Task Validation_and_missing_items_are_ordinary_errors()
    {
        var empty = await Client.PostAsJsonAsync(
            ConversationsUrl, new { connectionId = ConnectionId, question = " " }, Json, Ct);
        var unknown = await Client.PostAsJsonAsync(
            ConversationsUrl, new { connectionId = Guid.NewGuid(), question = "oi" }, Json, Ct);
        var missing = await Client.PostAsJsonAsync(
            $"{ConversationsUrl}/{Guid.NewGuid()}/messages", new { question = "oi" }, Json, Ct);

        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadProblemCodeAsync(unknown)).ShouldBe("connection_not_found");
        (await ReadProblemCodeAsync(missing)).ShouldBe("conversation_not_found");
        (await CountAsync("conversations")).ShouldBe(0);
    }

    [Fact]
    public async Task The_chat_requires_the_account_and_the_csrf_header()
    {
        var body = new { connectionId = ConnectionId, question = "oi" };
        var anonymous = await Factory.CreateApiClient().PostAsJsonAsync(ConversationsUrl, body, Json, Ct);
        var settings = await Factory.CreateApiClient().GetAsync("/api/chat/settings", Ct);
        var withoutHeader = await Factory.CreateClient().PostAsJsonAsync(ConversationsUrl, body, Json, Ct);

        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        settings.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        withoutHeader.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        Provider.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_explanation_is_enabled_by_default()
    {
        var settings = await ReadJsonAsync(await Client.GetAsync("/api/chat/settings", Ct));

        settings.GetProperty("explanationEnabled").GetBoolean().ShouldBeTrue();
    }
}
