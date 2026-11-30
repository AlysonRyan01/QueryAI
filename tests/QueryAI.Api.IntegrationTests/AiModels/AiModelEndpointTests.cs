using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;
using QueryAI.Api.IntegrationTests.Questions;

namespace QueryAI.Api.IntegrationTests.AiModels;

public sealed class AiModelEndpointTests(PostgresFixture postgres) : QuestionTestBase(postgres)
{
    private const string Catalog =
        """
        {"data":[
          {"id":"acme/a","name":"Modelo A","pricing":{"prompt":"0.000001","completion":"0.000002"},"supported_parameters":["tools","tool_choice","structured_outputs"]},
          {"id":"acme/b","name":"Modelo B","supported_parameters":["tools","tool_choice"]},
          {"id":"acme/c","name":"Modelo C","supported_parameters":["max_tokens"]}
        ]}
        """;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Provider.Catalog = Catalog;
    }

    private Task<HttpResponseMessage> AddAsync(string modelId) =>
        Client.PostAsJsonAsync("/api/ai/models", new { modelId }, Json, Ct);

    private async Task<Guid> AddedAsync(string modelId)
    {
        var response = await AddAsync(modelId);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task The_catalog_lists_compatible_models_with_prices()
    {
        var models = await ReadJsonAsync(await Client.GetAsync("/api/ai/catalog?search=modelo", Ct));

        models.GetArrayLength().ShouldBe(2);
        models[0].GetProperty("inputPricePerMillion").GetDecimal().ShouldBe(1m);
        models[1].GetProperty("structuredOutput").GetBoolean().ShouldBeFalse();
        await Client.GetAsync("/api/ai/catalog", Ct);
        Provider.CatalogCalls.ShouldBe(1);
    }

    [Fact]
    public async Task Models_are_added_chosen_and_removed_with_the_expected_codes()
    {
        var first = await AddedAsync("acme/a");
        var second = await AddedAsync("acme/b");

        (await ReadProblemCodeAsync(await AddAsync("acme/a"))).ShouldBe("model_already_listed");
        var unknown = await AddAsync("acme/x");
        unknown.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await ReadProblemCodeAsync(unknown)).ShouldBe("model_not_found");
        (await ReadProblemCodeAsync(await AddAsync("acme/c"))).ShouldBe("model_not_compatible");

        (await Client.PutAsync($"/api/ai/models/{second}/default", null, Ct)).StatusCode
            .ShouldBe(HttpStatusCode.NoContent);
        (await Client.DeleteAsync($"/api/ai/models/{second}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await Client.DeleteAsync($"/api/ai/models/{second}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var settings = await ReadJsonAsync(await Client.GetAsync("/api/ai", Ct));
        var remaining = settings.GetProperty("models").EnumerateArray().ToList().ShouldHaveSingleItem();
        remaining.GetProperty("id").GetGuid().ShouldBe(first);
        remaining.GetProperty("isDefault").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task A_new_default_is_used_by_the_next_question_without_restarting()
    {
        await SeedShopAsync();
        await AddedAsync("acme/a");
        var second = await AddedAsync("acme/b");
        (await AskAsync()).GetProperty("model").GetString().ShouldBe("acme/a");

        await Client.PutAsync($"/api/ai/models/{second}/default", null, Ct);
        var answer = await AskAsync();

        answer.GetProperty("model").GetString().ShouldBe("acme/b");
        Provider.ChatRequests[^1].Body.ShouldNotContain("response_format");
        Provider.ChatRequests[2].Body.ShouldContain("response_format");
    }

    [Fact]
    public async Task Simultaneous_changes_keep_a_single_default()
    {
        var additions = await Task.WhenAll(AddAsync("acme/a"), AddAsync("acme/b"), AddAsync("acme/a"));
        additions.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(2);
        var ids = (await ReadJsonAsync(await Client.GetAsync("/api/ai", Ct))).GetProperty("models")
            .EnumerateArray().Select(m => m.GetProperty("id").GetGuid()).ToList();

        var changes = await Task.WhenAll(Enumerable.Range(0, 12)
            .Select(i => Client.PutAsync($"/api/ai/models/{ids[i % 2]}/default", null, Ct)));

        changes.ShouldAllBe(r => r.StatusCode == HttpStatusCode.NoContent);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "ai_models WHERE is_default")).ShouldBe(1);
    }

    [Fact]
    public async Task An_unavailable_catalog_is_a_bad_gateway()
    {
        Provider.FailWith = HttpStatusCode.InternalServerError;

        var response = await Client.GetAsync("/api/ai/catalog", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldNotContain("DETALHE-DO-PROVEDOR");
    }

    [Fact]
    public async Task Changes_require_the_account_and_the_csrf_header()
    {
        var anonymous = Factory.CreateApiClient();
        var withoutHeader = Factory.CreateClient();

        (await anonymous.GetAsync("/api/ai/catalog", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.PostAsJsonAsync("/api/ai/models", new { modelId = "acme/a" }, Json, Ct)).StatusCode
            .ShouldBe(HttpStatusCode.Unauthorized);
        (await withoutHeader.PostAsJsonAsync("/api/ai/models", new { modelId = "acme/a" }, Json, Ct)).StatusCode
            .ShouldBe(HttpStatusCode.BadRequest);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "ai_models")).ShouldBe(0);
    }
}
