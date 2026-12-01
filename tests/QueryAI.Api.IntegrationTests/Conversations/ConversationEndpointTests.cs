using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;

namespace QueryAI.Api.IntegrationTests.Conversations;

public sealed class ConversationEndpointTests(PostgresFixture postgres) : ChatTestBase(postgres)
{
    private async Task<Guid> ConversationAsync(string question = "quais clientes existem?")
    {
        var events = await StartAsync(question);
        return EventData(events, "started").GetProperty("conversationId").GetGuid();
    }

    [Fact]
    public async Task Conversations_are_listed_and_reopened_without_calling_the_ai()
    {
        var first = await ConversationAsync("primeira");
        var second = await ConversationAsync("segunda");
        await ContinueAsync(first, "complemento");
        var calls = Provider.ChatRequests.Count;

        var list = await ReadJsonAsync(await Client.GetAsync(ConversationsUrl, Ct));
        var detail = await ReadJsonAsync(await Client.GetAsync($"{ConversationsUrl}/{first}", Ct));

        list.EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ShouldBe([first, second]);
        list[0].GetProperty("title").GetString().ShouldBe("primeira");
        list[0].GetProperty("connectionName").GetString().ShouldBe("Loja");
        var exchanges = detail.GetProperty("exchanges");
        exchanges.GetArrayLength().ShouldBe(2);
        exchanges[0].GetProperty("status").GetString().ShouldBe("Completed");
        exchanges[0].GetProperty("explanation").GetString().ShouldBe("Explicação de teste.");
        exchanges[0].GetProperty("sql").GetString().ShouldNotBeNullOrWhiteSpace();
        exchanges[0].TryGetProperty("rows", out _).ShouldBeFalse();
        detail.GetProperty("inputTokens").GetInt32().ShouldBe(800);
        Provider.ChatRequests.Count.ShouldBe(calls);
    }

    [Fact]
    public async Task The_saved_statement_runs_again_linked_to_its_question()
    {
        var id = await ConversationAsync();
        var exchange = (await ReadJsonAsync(await Client.GetAsync($"{ConversationsUrl}/{id}", Ct)))
            .GetProperty("exchanges")[0];

        var response = await Client.PostAsJsonAsync(
            QueriesUrl,
            new { statement = exchange.GetProperty("sql").GetString(), questionId = exchange.GetProperty("questionId").GetGuid() },
            Json,
            Ct);

        StatusOf(await ReadJsonAsync(response)).ShouldBe("Succeeded");
        (await MigrationTests.CountAsync(Factory.ConnectionString, "query_records WHERE question_id IS NOT NULL"))
            .ShouldBe(2);
    }

    [Fact]
    public async Task Deleting_removes_the_texts_and_keeps_the_records()
    {
        var id = await ConversationAsync();

        var deleted = await Client.DeleteAsync($"{ConversationsUrl}/{id}", Ct);
        var again = await Client.DeleteAsync($"{ConversationsUrl}/{id}", Ct);
        var read = await Client.GetAsync($"{ConversationsUrl}/{id}", Ct);

        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        again.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadProblemCodeAsync(read)).ShouldBe("conversation_not_found");
        (await MigrationTests.CountAsync(Factory.ConnectionString, "conversation_exchanges")).ShouldBe(0);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "question_records")).ShouldBe(1);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "query_records")).ShouldBe(1);
    }

    [Fact]
    public async Task A_conversation_of_a_removed_connection_can_be_read_but_not_continued()
    {
        var id = await ConversationAsync();
        (await Client.DeleteAsync($"/api/connections/{ConnectionId}", Ct)).EnsureSuccessStatusCode();

        var detail = await ReadJsonAsync(await Client.GetAsync($"{ConversationsUrl}/{id}", Ct));
        var continued = await Client.PostAsJsonAsync(
            $"{ConversationsUrl}/{id}/messages", new { question = "mais" }, Json, Ct);

        detail.GetProperty("connectionExists").GetBoolean().ShouldBeFalse();
        detail.GetProperty("connectionName").GetString().ShouldBe("Loja");
        (await ReadProblemCodeAsync(continued)).ShouldBe("connection_not_found");
        (await Client.DeleteAsync($"{ConversationsUrl}/{id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task The_operations_require_the_account_and_the_csrf_header()
    {
        var id = await ConversationAsync();
        var anonymous = Factory.CreateApiClient();

        (await anonymous.GetAsync(ConversationsUrl, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.GetAsync($"{ConversationsUrl}/{id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.DeleteAsync($"{ConversationsUrl}/{id}", Ct)).StatusCode
            .ShouldBe(HttpStatusCode.Unauthorized);
        (await Factory.CreateClient().DeleteAsync($"{ConversationsUrl}/{id}", Ct)).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "conversations")).ShouldBe(1);
    }
}
