using QueryAI.Application.AiModels.Requests;
using QueryAI.Application.AiModels.Services;
using QueryAI.Application.Questions.Settings;
using QueryAI.Application.Tests.Fakes;

namespace QueryAI.Application.Tests.AiModels;

public sealed class AiModelServiceTests : IDisposable
{
    private readonly InMemoryAiModelRepository _models = new();
    private readonly FakeAiChatClient _chat = new();
    private readonly FakeAiModelCatalog _catalog = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeClock _clock = new();
    private readonly AiModelGate _gate = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AiModelService Service() =>
        new(_models, _chat, _catalog, _uow, _clock, new QuestionLimitSettings(), _gate);

    public void Dispose() => _gate.Dispose();

    private async Task<Guid> AddedAsync(string modelId)
    {
        _catalog.Add(modelId);
        _clock.UtcNow = _clock.UtcNow.AddMinutes(1);
        var result = await Service().AddAsync(new AddAiModelRequest(modelId), Ct);
        result.IsSuccess.ShouldBeTrue();
        return result.Value.Id;
    }

    [Fact]
    public async Task Without_a_key_the_catalog_and_the_additions_are_unavailable()
    {
        _chat.IsConfigured = false;

        (await Service().SearchCatalogAsync(null, Ct)).Error!.Code.ShouldBe("ai_not_configured");
        (await Service().AddAsync(new AddAiModelRequest("p/m"), Ct)).Error!.Code.ShouldBe("ai_not_configured");
        _catalog.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task The_search_matches_name_or_identifier_among_models_with_tools()
    {
        _catalog.Add("acme/alpha", "Primeiro");
        _catalog.Add("acme/beta", "Segundo", structured: false);
        _catalog.Add("acme/gamma", "Terceiro", tools: false);

        var byName = (await Service().SearchCatalogAsync("SEGUNDO", Ct)).Value;
        var byId = (await Service().SearchCatalogAsync(" alpha ", Ct)).Value;
        var all = (await Service().SearchCatalogAsync(null, Ct)).Value;

        byName.ShouldHaveSingleItem().StructuredOutput.ShouldBeFalse();
        byId.ShouldHaveSingleItem().ModelId.ShouldBe("acme/alpha");
        all.Select(m => m.ModelId).ShouldBe(["acme/alpha", "acme/beta"]);
    }

    [Fact]
    public async Task The_search_returns_at_most_50_and_limits_the_text()
    {
        for (var index = 0; index < 80; index++)
        {
            _catalog.Add($"acme/m{index:00}");
        }

        (await Service().SearchCatalogAsync(null, Ct)).Value.Count.ShouldBe(50);
        (await Service().SearchCatalogAsync(new string('a', 101), Ct)).Error!.Code.ShouldBe("validation_failed");
    }

    [Fact]
    public async Task An_unavailable_catalog_is_reported()
    {
        _catalog.Unavailable = true;

        (await Service().SearchCatalogAsync(null, Ct)).Error!.Code.ShouldBe("ai_catalog_unavailable");
        (await Service().AddAsync(new AddAiModelRequest("p/m"), Ct)).Error!.Code.ShouldBe("ai_catalog_unavailable");
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task An_empty_identifier_is_invalid(string? modelId) =>
        (await Service().AddAsync(new AddAiModelRequest(modelId), Ct)).Error!.Code.ShouldBe("validation_failed");

    [Fact]
    public async Task Unknown_incompatible_and_repeated_models_are_refused()
    {
        _catalog.Add("acme/sem-ferramentas", tools: false);
        await AddedAsync("acme/alpha");

        async Task<string> CodeAsync(string modelId) =>
            (await Service().AddAsync(new AddAiModelRequest(modelId), Ct)).Error!.Code;

        (await CodeAsync("acme/inexistente")).ShouldBe("model_not_found");
        (await CodeAsync("acme/sem-ferramentas")).ShouldBe("model_not_compatible");
        (await CodeAsync("acme/alpha")).ShouldBe("model_already_listed");
        _models.Models.Count.ShouldBe(1);
    }

    [Fact]
    public async Task The_capability_and_name_come_from_the_catalog()
    {
        _catalog.Add("acme/alpha", "Nome do catálogo", structured: false);

        var added = (await Service().AddAsync(new AddAiModelRequest(" acme/alpha "), Ct)).Value;

        added.Name.ShouldBe("Nome do catálogo");
        added.StructuredOutput.ShouldBeFalse();
        added.IsDefault.ShouldBeTrue();
    }

    [Fact]
    public async Task The_list_holds_at_most_20_models()
    {
        for (var index = 0; index < 20; index++)
        {
            await AddedAsync($"acme/m{index}");
        }

        _catalog.Add("acme/extra");

        (await Service().AddAsync(new AddAiModelRequest("acme/extra"), Ct)).Error!.Code
            .ShouldBe("model_limit_reached");
    }

    [Fact]
    public async Task The_first_model_is_the_default_and_the_oldest_takes_over_on_removal()
    {
        var first = await AddedAsync("acme/a");
        var second = await AddedAsync("acme/b");
        var third = await AddedAsync("acme/c");
        _models.Models.Single(m => m.IsDefault).Id.ShouldBe(first);

        (await Service().SetDefaultAsync(third, Ct)).IsSuccess.ShouldBeTrue();
        _models.Models.Single(m => m.IsDefault).Id.ShouldBe(third);
        (await Service().SetDefaultAsync(third, Ct)).IsSuccess.ShouldBeTrue();

        (await Service().RemoveAsync(third, Ct)).IsSuccess.ShouldBeTrue();
        _models.Models.Single(m => m.IsDefault).Id.ShouldBe(first);
        await Service().RemoveAsync(second, Ct);
        _models.Models.Single(m => m.IsDefault).Id.ShouldBe(first);
        await Service().RemoveAsync(first, Ct);
        _models.Models.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unknown_entries_are_reported()
    {
        (await Service().RemoveAsync(Guid.NewGuid(), Ct)).Error!.Code.ShouldBe("model_entry_not_found");
        (await Service().SetDefaultAsync(Guid.NewGuid(), Ct)).Error!.Code.ShouldBe("model_entry_not_found");
    }
}
