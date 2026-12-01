using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Questions;

namespace QueryAI.Api.IntegrationTests.Conversations;

public abstract class ChatTestBase(PostgresFixture postgres) : QuestionTestBase(postgres)
{
    protected const string ConversationsUrl = "/api/conversations";

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await SeedShopAsync();
        await AddModelRowAsync();
    }

    protected Task<List<StreamedEvent>> StartAsync(string question = "quais clientes existem?") =>
        SendAsync(ConversationsUrl, new { connectionId = ConnectionId, question });

    protected Task<List<StreamedEvent>> ContinueAsync(Guid conversationId, string question) =>
        SendAsync($"{ConversationsUrl}/{conversationId}/messages", new { question });

    protected static JsonElement EventData(IEnumerable<StreamedEvent> events, string name) =>
        events.Single(e => e.Name == name).Data;

    protected static List<StreamedEvent> Parse(string body) =>
        body.Replace("\r", string.Empty, StringComparison.Ordinal)
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(block =>
            {
                var lines = block.Split('\n');
                var name = lines.Single(l => l.StartsWith("event:", StringComparison.Ordinal))[6..].Trim();
                var data = string.Join('\n', lines
                    .Where(l => l.StartsWith("data:", StringComparison.Ordinal))
                    .Select(l => l[5..].TrimStart()));
                return new StreamedEvent(name, JsonDocument.Parse(data).RootElement);
            })
            .ToList();

    private async Task<List<StreamedEvent>> SendAsync(string url, object body)
    {
        var response = await Client.PostAsJsonAsync(url, body, Json, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/event-stream");
        response.Headers.GetValues("X-Accel-Buffering").ShouldBe(["no"]);
        return Parse(await response.Content.ReadAsStringAsync(Ct));
    }
}
