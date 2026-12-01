using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;

namespace QueryAI.Api.IntegrationTests.Conversations;

public sealed class ConversationContextFlowTests(PostgresFixture postgres) : ChatTestBase(postgres)
{
    private const string First = "SELECT c.apelido, c.nome FROM loja.clientes c ORDER BY c.id";

    private async Task<(Guid Id, int Calls)> FirstAnswerAsync()
    {
        await External.ExecuteAsync("UPDATE loja.clientes SET apelido = 'VALOR-DA-PRIMEIRA' WHERE id = 1");
        Provider.Answer = FakeOpenRouterHandler.SqlAnswer(First);
        Provider.Explanation = """{"explanation":"TEXTO-DA-PRIMEIRA"}""";
        var events = await StartAsync("pergunta original");
        return (EventData(events, "started").GetProperty("conversationId").GetGuid(), Provider.ChatRequests.Count);
    }

    private string GenerationSentAfter(int calls) =>
        string.Join('\n', Provider.ChatRequests.Skip(calls)
            .Where(r => !FakeOpenRouterHandler.IsExplanation(r.Body))
            .Select(r => r.Body));

    [Fact]
    public async Task A_follow_up_sends_the_earlier_question_and_statement_but_no_results()
    {
        var (id, calls) = await FirstAnswerAsync();
        Provider.Answer = FakeOpenRouterHandler.SqlAnswer("SELECT c.nome FROM loja.clientes c");

        await ContinueAsync(id, "e só o primeiro?");

        var sent = GenerationSentAfter(calls);
        sent.ShouldContain("pergunta original");
        sent.ShouldContain("ORDER BY c.id");
        sent.ShouldNotContain("VALOR-DA-PRIMEIRA");
        sent.ShouldNotContain("TEXTO-DA-PRIMEIRA");
    }

    [Fact]
    public async Task An_item_blocked_later_leaves_the_context()
    {
        var (id, calls) = await FirstAnswerAsync();
        var nickname = ColumnNamed(ObjectNamed(await ReadStructureAsync(), "clientes"), "apelido")
            .GetProperty("id").GetGuid();
        (await Client.PutAsJsonAsync($"{StructureUrl}/columns/{nickname}", new { isExcluded = true }, Json, Ct))
            .EnsureSuccessStatusCode();
        Provider.Answer = FakeOpenRouterHandler.SqlAnswer("SELECT c.nome FROM loja.clientes c");

        await ContinueAsync(id, "e agora?");

        var sent = GenerationSentAfter(calls);
        sent.ShouldNotContain("apelido");
        sent.ShouldNotContain("pergunta original");
    }
}
