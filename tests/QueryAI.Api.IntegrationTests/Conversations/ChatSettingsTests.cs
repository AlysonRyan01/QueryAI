using System.Net;
using System.Net.Http.Json;
using System.Text;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;

namespace QueryAI.Api.IntegrationTests.Conversations;

public sealed class ChatSettingsTests(PostgresFixture postgres) : ChatTestBase(postgres)
{
    private const string SettingsUrl = "/api/chat/settings";

    private Task<HttpResponseMessage> SaveAsync(bool enabled) =>
        Client.PutAsJsonAsync(SettingsUrl, new { explanationEnabled = enabled }, Json, Ct);

    [Fact]
    public async Task With_the_explanation_disabled_no_request_contains_rows()
    {
        (await SaveAsync(false)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var events = await StartAsync();

        EventData(events, "explanation").GetProperty("status").GetString().ShouldBe("Disabled");
        EventData(events, "result").GetProperty("rows").GetArrayLength().ShouldBe(2);
        Provider.ExplanationRequests.ShouldBeEmpty();
        Provider.ChatRequests.Count.ShouldBe(3);
        Provider.ChatRequests.ShouldAllBe(r => !r.Body.Contains("Bruno"));
    }

    [Fact]
    public async Task The_choice_survives_a_restart()
    {
        await SaveAsync(false);

        await using var restarted = new QueryAIWebApplicationFactory(Factory.ConnectionString);
        var client = restarted.CreateApiClient();
        (await LoginAsync(client, QueryAIWebApplicationFactory.AccountEmail, QueryAIWebApplicationFactory.AccountPassword))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        var settings = await ReadJsonAsync(await client.GetAsync(SettingsUrl, Ct));

        settings.GetProperty("explanationEnabled").GetBoolean().ShouldBeFalse();
        await SaveAsync(true);
        (await ReadJsonAsync(await client.GetAsync(SettingsUrl, Ct))).GetProperty("explanationEnabled").GetBoolean()
            .ShouldBeTrue();
        (await MigrationTests.CountAsync(Factory.ConnectionString, "chat_settings")).ShouldBe(1);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"explanationEnabled\":null}")]
    [InlineData("{\"explanationEnabled\":\"sim\"}")]
    public async Task An_invalid_body_is_refused(string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        var response = await Client.PutAsync(SettingsUrl, content, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "chat_settings")).ShouldBe(0);
    }

    [Fact]
    public async Task Saving_requires_the_account_and_the_csrf_header()
    {
        var body = new { explanationEnabled = false };

        (await Factory.CreateApiClient().PutAsJsonAsync(SettingsUrl, body, Json, Ct)).StatusCode
            .ShouldBe(HttpStatusCode.Unauthorized);
        (await Factory.CreateClient().PutAsJsonAsync(SettingsUrl, body, Json, Ct)).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "chat_settings")).ShouldBe(0);
    }

    [Fact]
    public async Task The_conversation_totals_include_the_explanation()
    {
        var events = await StartAsync();
        var id = EventData(events, "started").GetProperty("conversationId").GetGuid();

        var detail = await ReadJsonAsync(await Client.GetAsync($"{ConversationsUrl}/{id}", Ct));
        var usage = await ReadJsonAsync(await Client.GetAsync("/api/ai/usage", Ct));

        detail.GetProperty("inputTokens").GetInt32().ShouldBe(400);
        detail.GetProperty("cost").GetDecimal().ShouldBe(0.001m);
        usage.GetProperty("today").GetProperty("inputTokens").GetInt64().ShouldBe(400);
        usage.GetProperty("today").GetProperty("questions").GetInt32().ShouldBe(1);
    }
}
