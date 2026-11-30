using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;
using QueryAI.Domain.Questions.Enums;

namespace QueryAI.Api.IntegrationTests.Questions;

public sealed class QuestionUsageTests(PostgresFixture postgres) : QuestionTestBase(postgres)
{
    protected override IReadOnlyDictionary<string, string?> ExtraSettings => new Dictionary<string, string?>
    {
        ["QUERYAI_AI_QUESTIONS_PER_MINUTE"] = "3",
    };

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await SeedShopAsync();
        await AddModelRowAsync();
    }

    private async Task InsertPastAsync(string createdAt, decimal cost, string status = "Answered", bool called = true) =>
        await MigrationTests.ScalarAsync(Factory.ConnectionString, FormattableString.Invariant($"""
            INSERT INTO question_records
                (id, connection_id, connection_name, question, model_id, status, called_provider, input_tokens, output_tokens, cost, tool_rounds, duration_ms, created_at_utc)
            VALUES (gen_random_uuid(), gen_random_uuid(), 'Loja', 'antiga', 'p/m', '{status}', {called}, 10, 1, {cost}, 1, 1, {createdAt})
            """));

    [Fact]
    public async Task Simultaneous_questions_never_pass_the_limit()
    {
        var answers = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => AskAsync()));

        answers.Count(a => StatusOf(a) == nameof(QuestionStatus.Answered)).ShouldBe(3);
        var refused = answers.Where(a => StatusOf(a) == nameof(QuestionStatus.LimitReached)).ToList();
        refused.Count.ShouldBe(7);
        refused.ShouldAllBe(a => CodeOf(a) == "per_minute" && a.GetProperty("retryAtUtc").ValueKind == JsonValueKind.String);
        (await MigrationTests.CountAsync(Factory.ConnectionString, "question_records WHERE called_provider"))
            .ShouldBe(3);
    }

    [Fact]
    public async Task Totals_cover_the_day_and_the_month_in_UTC_including_failures()
    {
        const string today = "date_trunc('day', now() AT TIME ZONE 'UTC') AT TIME ZONE 'UTC'";
        const string month = "date_trunc('month', now() AT TIME ZONE 'UTC') AT TIME ZONE 'UTC'";
        await InsertPastAsync(today, 1m, "ProviderFailed");
        await InsertPastAsync($"({today}) - interval '1 second'", 2m);
        await InsertPastAsync($"({month}) - interval '1 second'", 4m);
        await InsertPastAsync(today, 8m, "Refused", called: false);
        await AskAsync();

        var usage = await ReadJsonAsync(await Client.GetAsync("/api/ai/usage", Ct));

        var now = DateTimeOffset.UtcNow;
        var yesterdayInMonth = now.Day > 1;
        usage.GetProperty("today").GetProperty("questions").GetInt32().ShouldBe(2);
        usage.GetProperty("today").GetProperty("cost").GetDecimal().ShouldBe(1.00075m);
        usage.GetProperty("today").GetProperty("inputTokens").GetInt64().ShouldBe(310);
        usage.GetProperty("month").GetProperty("questions").GetInt32().ShouldBe(yesterdayInMonth ? 3 : 2);
        usage.GetProperty("month").GetProperty("cost").GetDecimal()
            .ShouldBe(yesterdayInMonth ? 3.00075m : 1.00075m);
    }

    [Fact]
    public async Task An_empty_instance_has_zero_totals_and_requires_the_account()
    {
        var usage = await ReadJsonAsync(await Client.GetAsync("/api/ai/usage", Ct));
        var anonymous = await Factory.CreateApiClient().GetAsync("/api/ai/usage", Ct);

        usage.GetProperty("today").GetProperty("questions").GetInt32().ShouldBe(0);
        usage.GetProperty("month").GetProperty("cost").GetDecimal().ShouldBe(0m);
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
