using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;
using QueryAI.Domain.Querying.Enums;
using QueryAI.Domain.Questions.Enums;

namespace QueryAI.Api.IntegrationTests.Questions;

public sealed class QuestionFlowTests(PostgresFixture postgres) : QuestionTestBase(postgres)
{
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await SeedShopAsync();
    }

    [Fact]
    public async Task A_question_returns_sql_that_runs_through_the_query_operation_and_is_linked()
    {
        await AddModelRowAsync();

        var answer = await AskAsync();
        var sql = answer.GetProperty("sql").GetString()!;
        var response = await Client.PostAsJsonAsync(
            QueriesUrl, new { statement = sql, questionId = answer.GetProperty("recordId").GetGuid() }, Json, Ct);
        var executed = await ReadJsonAsync(response);

        StatusOf(answer).ShouldBe(nameof(QuestionStatus.Answered));
        answer.GetProperty("model").GetString().ShouldBe("provedor/modelo");
        answer.GetProperty("inputTokens").GetInt32().ShouldBe(300);
        answer.GetProperty("cost").GetDecimal().ShouldBe(0.00075m);
        StatusOf(executed).ShouldBe(nameof(ExecutionStatus.Succeeded));
        RowsOf(executed).Count.ShouldBe(2);
        (await MigrationTests.CountAsync(
            Factory.ConnectionString,
            "query_records e JOIN question_records q ON q.id = e.question_id WHERE q.status = 'Answered' AND q.cost = 0.00075 AND q.tool_rounds = 1"))
            .ShouldBe(1);
        Provider.ChatRequests.Count.ShouldBe(3);
        Provider.ChatRequests.ShouldAllBe(r => r.Body.Contains("\"data_collection\":\"deny\""));
    }

    [Fact]
    public async Task The_question_itself_runs_nothing_on_the_external_database()
    {
        await AddModelRowAsync();

        await AskAsync();

        (await MigrationTests.CountAsync(Factory.ConnectionString, "query_records")).ShouldBe(0);
    }

    [Fact]
    public async Task Provider_failures_are_answered_with_a_code_and_without_provider_text()
    {
        await AddModelRowAsync();
        Provider.FailWith = HttpStatusCode.PaymentRequired;

        var answer = await AskAsync();

        StatusOf(answer).ShouldBe(nameof(QuestionStatus.ProviderFailed));
        CodeOf(answer).ShouldBe("no_credits");
        answer.ToString().ShouldNotContain("DETALHE-DO-PROVEDOR");
        (await MigrationTests.CountAsync(
            Factory.ConnectionString, "question_records WHERE failure_code = 'NoCredits'")).ShouldBe(1);
    }

    [Fact]
    public async Task Cancelling_the_request_records_the_question_as_cancelled()
    {
        await AddModelRowAsync();
        Provider.Hang = true;
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var request = Client.PostAsJsonAsync(QuestionsUrl, new { question = "oi" }, Json, cancellation.Token);
        while (Provider.ChatRequests.Count == 0)
        {
            await Task.Delay(20, Ct);
        }

        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => request);
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (await MigrationTests.CountAsync(
                    Factory.ConnectionString, "question_records WHERE status = 'Cancelled'") == 1)
            {
                break;
            }

            await Task.Delay(50, Ct);
        }

        (await MigrationTests.CountAsync(Factory.ConnectionString, "question_records WHERE status = 'Cancelled'"))
            .ShouldBe(1);
    }

    [Fact]
    public async Task Without_a_model_the_question_is_refused()
    {
        var answer = await AskAsync();

        StatusOf(answer).ShouldBe(nameof(QuestionStatus.Refused));
        CodeOf(answer).ShouldBe("no_model");
        Provider.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_settings_show_the_models_without_the_key()
    {
        await AddModelRowAsync();

        var response = await Client.GetAsync("/api/ai", Ct);
        var settings = await ReadJsonAsync(response);

        settings.GetProperty("configured").GetBoolean().ShouldBeTrue();
        settings.GetProperty("dataCollectionAllowed").GetBoolean().ShouldBeFalse();
        settings.GetProperty("models")[0].GetProperty("modelId").GetString().ShouldBe("provedor/modelo");
        settings.GetProperty("limits").GetProperty("perDay").GetInt32().ShouldBe(200);
        settings.ToString().ShouldNotContain(Key);
    }

    [Fact]
    public async Task Both_operations_require_the_account()
    {
        var anonymous = Factory.CreateApiClient();

        (await anonymous.GetAsync("/api/ai", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.PostAsJsonAsync(QuestionsUrl, new { question = "oi" }, Json, Ct)).StatusCode
            .ShouldBe(HttpStatusCode.Unauthorized);
        Provider.Requests.ShouldBeEmpty();
    }
}
