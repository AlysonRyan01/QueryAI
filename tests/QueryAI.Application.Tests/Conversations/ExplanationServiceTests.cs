using System.Text.Json;
using QueryAI.Application.Abstractions.Ai.Enums;
using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Application.Conversations.Models;
using QueryAI.Application.Conversations.Services;
using QueryAI.Application.Questions.Settings;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.Conversations.Enums;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Tests.Conversations;

public sealed class ExplanationServiceTests
{
    private readonly FakeAiChatClient _chat = new();
    private readonly QuestionLimitSettings _limits = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static List<IReadOnlyList<string?>> Rows(int count, string value = "v") =>
        Enumerable.Range(0, count).Select(i => (IReadOnlyList<string?>)[$"{value}{i}", null]).ToList();

    private Task<ExplanationResult> ExplainAsync(
        IReadOnlyList<IReadOnlyList<string?>> rows,
        bool truncated = false,
        bool structured = true,
        TimeSpan? timeout = null) =>
        new ExplanationService(_chat, _limits) { Timeout = timeout ?? TimeSpan.FromSeconds(5) }.ExplainAsync(
            new ExplanationRequest("pergunta?", "SELECT 1", ["nome", "vazio"], rows, truncated, "p/m", structured),
            Ct);

    private AiChatRequest Sent => _chat.Requests.ShouldHaveSingleItem();

    private JsonElement Payload =>
        JsonDocument.Parse(Sent.Messages.Single(m => m.Role == AiMessageRole.User).Content!).RootElement;

    private string Instructions => Sent.Messages.Single(m => m.Role == AiMessageRole.System).Content!;

    [Fact]
    public async Task Only_the_question_statement_columns_and_rows_are_sent_without_tools()
    {
        _chat.ReplyExplanation(" São duas linhas. ");

        var result = await ExplainAsync(Rows(2));

        result.Status.ShouldBe(ExplanationStatus.Generated);
        result.Text.ShouldBe("São duas linhas.");
        result.RowsExplained.ShouldBe(2);
        result.Partial.ShouldBeFalse();
        result.Message.ShouldBeNull();
        result.Usage.ShouldBe(FakeAiChatClient.CallUsage);
        Payload.EnumerateObject().Select(p => p.Name).ShouldBe(["question", "sql", "columns", "rows"]);
        Payload.GetProperty("rows")[0][0].GetString().ShouldBe("v0");
        Payload.GetProperty("rows")[0][1].ValueKind.ShouldBe(JsonValueKind.Null);
        Sent.Tools.ShouldBeEmpty();
        Sent.RequiredToolName.ShouldBeNull();
        Sent.ResponseSchema!.Name.ShouldBe("explanation_answer");
        Sent.ModelId.ShouldBe("p/m");
        Sent.MaxOutputTokens.ShouldBe(_limits.MaxOutputTokens);
        Instructions.ShouldContain("data");
        Instructions.ShouldNotContain("only the first");
    }

    [Fact]
    public async Task At_most_50_rows_are_sent_in_order_and_the_cut_is_announced()
    {
        _chat.ReplyExplanation("texto");

        var result = await ExplainAsync(Rows(80));

        Payload.GetProperty("rows").GetArrayLength().ShouldBe(50);
        Payload.GetProperty("rows")[49][0].GetString().ShouldBe("v49");
        result.RowsExplained.ShouldBe(50);
        result.Partial.ShouldBeTrue();
        result.Message!.ShouldContain("primeiras 50 linhas");
        Instructions.ShouldContain("only the first");
    }

    [Fact]
    public async Task A_result_cut_by_the_execution_is_partial_even_with_few_rows()
    {
        _chat.ReplyExplanation("texto");

        var result = await ExplainAsync(Rows(3), truncated: true);

        result.Partial.ShouldBeTrue();
        result.Message!.ShouldContain("primeiras 3 linhas");
    }

    [Fact]
    public async Task Cells_and_the_total_size_are_limited_to_whole_rows()
    {
        _chat.ReplyExplanation("texto");

        var result = await ExplainAsync(Rows(50, new string('x', 2_000)));

        var rows = Payload.GetProperty("rows");
        rows[0][0].GetString()!.Length.ShouldBe(500);
        rows.GetRawText().Length.ShouldBeLessThanOrEqualTo(20_000);
        rows.GetArrayLength().ShouldBeInRange(30, 40);
        rows.EnumerateArray().ShouldAllBe(r => r.GetArrayLength() == 2);
        result.RowsExplained.ShouldBe(rows.GetArrayLength());
        result.Partial.ShouldBeTrue();
    }

    [Fact]
    public async Task A_cell_is_not_cut_in_the_middle_of_a_symbol()
    {
        _chat.ReplyExplanation("texto");

        await ExplainAsync([[new string('x', 498) + "\U0001F600\U0001F600", null]]);

        Payload.GetProperty("rows")[0][0].GetString().ShouldBe(new string('x', 498) + "…");
    }

    [Fact]
    public async Task No_rows_means_no_call()
    {
        var result = await ExplainAsync([]);

        result.Status.ShouldBe(ExplanationStatus.NoRows);
        result.Message.ShouldBe("Nenhum resultado encontrado.");
        _chat.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_row_that_does_not_fit_means_no_call()
    {
        IReadOnlyList<string?> wide = Enumerable.Repeat<string?>(new string('x', 500), 60).ToList();

        var result = await ExplainAsync([wide]);

        result.Status.ShouldBe(ExplanationStatus.Unavailable);
        result.Message.ShouldNotBeNullOrWhiteSpace();
        _chat.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Without_structured_output_the_format_goes_in_the_instructions_and_a_fence_is_tolerated()
    {
        _chat.ReplyText("```json\n{\"explanation\":\"ok\"}\n```");

        var result = await ExplainAsync(Rows(1), structured: false);

        result.Text.ShouldBe("ok");
        Sent.ResponseSchema.ShouldBeNull();
        Instructions.ShouldContain("\"explanation\"");
    }

    [Theory]
    [InlineData("texto solto")]
    [InlineData("```json\n{\"explanation\":\"ok\"}\n```")]
    [InlineData("{\"explanation\":\"\"}")]
    [InlineData("{\"explanation\":1}")]
    [InlineData("{\"explanation\":\"a\",\"sql\":\"x\"}")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("{\"explanation\":\"\\ud800\"}")]
    public async Task An_answer_out_of_format_makes_the_explanation_unavailable(string answer)
    {
        _chat.ReplyText(answer);

        var result = await ExplainAsync(Rows(1));

        result.Status.ShouldBe(ExplanationStatus.Unavailable);
        result.Text.ShouldBeNull();
        result.Usage.ShouldBe(FakeAiChatClient.CallUsage);
    }

    [Fact]
    public async Task A_tool_call_in_the_answer_is_ignored_as_unavailable()
    {
        _chat.ReplyCall("run_sql", "{}");

        (await ExplainAsync(Rows(1))).Status.ShouldBe(ExplanationStatus.Unavailable);
        _chat.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_long_explanation_is_cut_at_4000_characters()
    {
        _chat.ReplyExplanation(new string('a', 3_999) + "\U0001F600 fim");

        var result = await ExplainAsync(Rows(1));

        result.Text.ShouldBe(new string('a', 3_999));
    }

    [Fact]
    public async Task A_provider_failure_keeps_the_consumption()
    {
        _chat.Fail(new AiProviderException(
            QuestionStatus.ProviderFailed, QuestionFailureCode.ProviderRateLimited, new QuestionUsage(3, 0, 0.1m)));

        var result = await ExplainAsync(Rows(1));

        result.Status.ShouldBe(ExplanationStatus.Unavailable);
        result.Message!.ShouldContain("limitou");
        result.Usage.ShouldBe(new QuestionUsage(3, 0, 0.1m));
    }

    [Fact]
    public async Task Taking_too_long_makes_the_explanation_unavailable()
    {
        _chat.Hang();

        var result = await ExplainAsync(Rows(1), timeout: TimeSpan.FromMilliseconds(80));

        result.Status.ShouldBe(ExplanationStatus.Unavailable);
        ExplanationService.DefaultTimeout.ShouldBe(TimeSpan.FromSeconds(60));
    }

    [Fact]
    public async Task Cancellation_is_propagated()
    {
        _chat.Hang();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _chat.WhileCalling = cancellation.Cancel;

        await Should.ThrowAsync<OperationCanceledException>(() => new ExplanationService(_chat, _limits).ExplainAsync(
            new ExplanationRequest("p", "SELECT 1", ["a"], [["1"]], false, "p/m", true), cancellation.Token));
    }
}
