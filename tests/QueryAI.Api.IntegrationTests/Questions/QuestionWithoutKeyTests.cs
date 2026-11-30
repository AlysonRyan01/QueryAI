using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Domain.Querying.Enums;

namespace QueryAI.Api.IntegrationTests.Questions;

public sealed class QuestionWithoutKeyTests(PostgresFixture postgres) : QuestionTestBase(postgres)
{
    protected override string? ConfiguredKey => null;

    [Fact]
    public async Task The_instance_works_and_only_the_question_is_unavailable()
    {
        await SeedShopAsync();
        await AddModelRowAsync();

        var answer = await AskAsync();
        var settings = await ReadJsonAsync(await Client.GetAsync("/api/ai", Ct));

        CodeOf(answer).ShouldBe("not_configured");
        settings.GetProperty("configured").GetBoolean().ShouldBeFalse();
        StatusOf(await RunAsync("SELECT nome FROM loja.clientes")).ShouldBe(nameof(ExecutionStatus.Succeeded));
        Provider.Requests.ShouldBeEmpty();
    }
}
