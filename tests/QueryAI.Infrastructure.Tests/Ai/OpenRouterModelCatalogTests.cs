using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Infrastructure.Ai.Services;
using QueryAI.Infrastructure.Ai.Settings;

namespace QueryAI.Infrastructure.Tests.Ai;

public sealed class OpenRouterModelCatalogTests : IDisposable
{
    private const string Models =
        """
        {"data":[
          {"id":"p/completo","name":"Completo","pricing":{"prompt":"0.0000025","completion":"0.00001"},"supported_parameters":["tools","tool_choice","structured_outputs"]},
          {"id":"p/so-ferramentas","pricing":{"prompt":"-1","completion":"abc"},"supported_parameters":["tools","tool_choice"]},
          {"id":"p/sem-escolha","name":"Sem escolha","supported_parameters":["tools","structured_outputs"]},
          {"id":"p/gratis:free","name":"Grátis","pricing":{"prompt":"0","completion":"0"}},
          {"id":"invalido","name":"Inválido"},
          {"name":"Sem identificador"},
          42
        ]}
        """;

    private readonly FakeHttpMessageHandler _handler = new();
    private readonly ManualClock _clock = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private OpenRouterModelCatalog Catalog() => new(
        new FakeHttpClientFactory(_handler),
        Options.Create(new OpenRouterSettings { ApiKey = "chave", BaseUrl = "https://provedor.test/api/v1" }),
        _clock,
        NullLogger<OpenRouterModelCatalog>.Instance);

    public void Dispose() => _handler.Dispose();

    [Fact]
    public async Task Capabilities_and_prices_per_million_are_read()
    {
        _handler.Respond = () => FakeHttpMessageHandler.Json(HttpStatusCode.OK, Models);

        var models = await Catalog().ListAsync(Ct);

        _handler.Requests.ShouldHaveSingleItem().Address.ToString().ShouldBe("https://provedor.test/api/v1/models");
        _handler.Requests[0].Method.ShouldBe(HttpMethod.Get);
        _handler.Requests[0].Headers["Authorization"].ShouldBe("Bearer chave");
        models.Select(m => m.ModelId)
            .ShouldBe(["p/completo", "p/so-ferramentas", "p/sem-escolha", "p/gratis:free"]);
        models[0].SupportsTools.ShouldBeTrue();
        models[0].SupportsStructuredOutput.ShouldBeTrue();
        models[0].InputPricePerMillion.ShouldBe(2.5m);
        models[0].OutputPricePerMillion.ShouldBe(10m);
        models[1].Name.ShouldBe("p/so-ferramentas");
        models[1].SupportsTools.ShouldBeTrue();
        models[1].SupportsStructuredOutput.ShouldBeFalse();
        models[1].InputPricePerMillion.ShouldBeNull();
        models[1].OutputPricePerMillion.ShouldBeNull();
        models[2].SupportsTools.ShouldBeFalse();
        models[3].InputPricePerMillion.ShouldBe(0m);
    }

    [Fact]
    public async Task The_list_is_kept_for_one_hour()
    {
        _handler.Respond = () => FakeHttpMessageHandler.Json(HttpStatusCode.OK, Models);
        var catalog = Catalog();

        await catalog.ListAsync(Ct);
        _clock.UtcNow = _clock.UtcNow.AddMinutes(59);
        await catalog.ListAsync(Ct);
        _handler.Requests.Count.ShouldBe(1);
        _clock.UtcNow = _clock.UtcNow.AddMinutes(2);
        await catalog.ListAsync(Ct);

        _handler.Requests.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(500, "{}")]
    [InlineData(200, "não é json")]
    [InlineData(200, "{}")]
    [InlineData(200, "{\"data\":1}")]
    [InlineData(200, "[]")]
    public async Task Failures_are_reported_and_not_kept(int status, string body)
    {
        _handler.Respond = () => FakeHttpMessageHandler.Json((HttpStatusCode)status, body);
        var catalog = Catalog();

        await Should.ThrowAsync<AiCatalogUnavailableException>(() => catalog.ListAsync(Ct));
        _handler.Respond = () => FakeHttpMessageHandler.Json(HttpStatusCode.OK, Models);

        (await catalog.ListAsync(Ct)).Count.ShouldBe(4);
    }

    [Fact]
    public async Task A_network_failure_is_reported()
    {
        _handler.Respond = () => throw new HttpRequestException("falha");

        await Should.ThrowAsync<AiCatalogUnavailableException>(() => Catalog().ListAsync(Ct));
    }
}
