using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;
using QueryAI.Api.IntegrationTests.Querying;

namespace QueryAI.Api.IntegrationTests.Questions;

public abstract class QuestionTestBase(PostgresFixture postgres) : QueryTestBase(postgres)
{
    protected const string Key = "sk-or-CHAVE-SECRETA-DE-TESTE";

    protected FakeOpenRouterHandler Provider { get; } = new();

    protected string QuestionsUrl => $"/api/connections/{ConnectionId}/questions";

    protected virtual string? ConfiguredKey => Key;

    protected virtual IReadOnlyDictionary<string, string?> ExtraSettings => new Dictionary<string, string?>();

    protected override IReadOnlyDictionary<string, string?> Settings =>
        new Dictionary<string, string?>(ExtraSettings) { ["QUERYAI_OPENROUTER_API_KEY"] = ConfiguredKey };

    protected override void ConfigureServices(IServiceCollection services) =>
        services.AddHttpClient("openrouter").ConfigurePrimaryHttpMessageHandler(() => Provider);

    protected Task AddModelRowAsync(
        string modelId = "provedor/modelo", bool isDefault = true, bool structuredOutput = true) =>
        MigrationTests.ScalarAsync(Factory.ConnectionString, $"""
            INSERT INTO ai_models (id, model_id, name, structured_output, is_default, created_at_utc)
            VALUES (gen_random_uuid(), '{modelId}', '{modelId}', {structuredOutput}, {isDefault}, now())
            """);

    protected async Task<JsonElement> AskAsync(string question = "quais clientes existem?")
    {
        var response = await Client.PostAsJsonAsync(QuestionsUrl, new { question }, Json, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await ReadJsonAsync(response);
    }

    protected static string? CodeOf(JsonElement result) => result.GetProperty("code").GetString();
}
