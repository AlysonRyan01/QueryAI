using QueryAI.Domain.Questions.Entities;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Domain.Tests.Questions;

public sealed class QuestionRecordTests
{
    private const string Model = "provedor/modelo";
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly QuestionUsage Usage = new(100, 20, 0.0001m);

    private static QuestionRecord Start(string question = "quantos clientes?", string name = "Loja") =>
        QuestionRecord.Start(Guid.NewGuid(), name, Guid.NewGuid(), question, Model, Now);

    [Fact]
    public void A_started_record_is_running_and_counts_for_the_limits()
    {
        var record = Start();

        record.Status.ShouldBe(QuestionStatus.Running);
        record.CalledProvider.ShouldBeTrue();
        record.ModelId.ShouldBe(Model);
        record.InputTokens.ShouldBe(0);
        record.OutputTokens.ShouldBe(0);
        record.Cost.ShouldBe(0m);
        record.ToolRounds.ShouldBe(0);
        record.DurationMs.ShouldBeNull();
        record.CreatedAtUtc.ShouldBe(Now);
    }

    [Fact]
    public void Question_and_name_limits_are_enforced()
    {
        Should.Throw<ArgumentException>(() => Start(question: "  "));
        Should.Throw<ArgumentException>(() => Start(question: new string('a', 2_001)));
        Should.Throw<ArgumentException>(() => Start(name: new string('a', 81)));
        Start(question: new string('a', 2_000)).Question.Length.ShouldBe(2_000);
    }

    [Fact]
    public void Null_characters_are_replaced_so_the_attempt_can_be_stored()
    {
        var record = Start(question: "oi \0");
        record.Complete(QuestionOutcome.Answered("select '\0'", Usage, 1), TimeSpan.Zero);

        record.Question.ShouldBe("oi \uFFFD");
        record.Sql.ShouldBe("select '\uFFFD'");
    }

    [Theory]
    [InlineData(QuestionFailureCode.NoModel, QuestionStatus.Refused)]
    [InlineData(QuestionFailureCode.StructureTooLarge, QuestionStatus.Refused)]
    [InlineData(QuestionFailureCode.PerMinute, QuestionStatus.LimitReached)]
    [InlineData(QuestionFailureCode.PerDay, QuestionStatus.LimitReached)]
    public void A_refusal_before_the_call_is_already_complete(QuestionFailureCode code, QuestionStatus status)
    {
        var record = QuestionRecord.Refuse(Guid.NewGuid(), "Loja", null, "pergunta", null, code, Now);

        record.Status.ShouldBe(status);
        record.FailureCode.ShouldBe(code);
        record.CalledProvider.ShouldBeFalse();
        record.ModelId.ShouldBeNull();
        record.DurationMs.ShouldBe(0);
        Should.Throw<InvalidOperationException>(
            () => record.Complete(QuestionOutcome.Cancelled(Usage, 0), TimeSpan.Zero));
    }

    [Fact]
    public void Only_pre_call_codes_can_refuse() =>
        Should.Throw<ArgumentException>(() => QuestionRecord.Refuse(
            Guid.NewGuid(), "Loja", null, "pergunta", null, QuestionFailureCode.NoCredits, Now));

    [Fact]
    public void An_answer_keeps_the_sql_and_the_usage()
    {
        var record = Start();

        record.Complete(QuestionOutcome.Answered("SELECT 1", Usage, 2), TimeSpan.FromMilliseconds(1500));

        record.Status.ShouldBe(QuestionStatus.Answered);
        record.Sql.ShouldBe("SELECT 1");
        record.Explanation.ShouldBeNull();
        record.FailureCode.ShouldBeNull();
        record.InputTokens.ShouldBe(100);
        record.OutputTokens.ShouldBe(20);
        record.Cost.ShouldBe(0.0001m);
        record.ToolRounds.ShouldBe(2);
        record.DurationMs.ShouldBe(1500);
        Should.Throw<InvalidOperationException>(
            () => record.Complete(QuestionOutcome.Cancelled(Usage, 0), TimeSpan.Zero));
    }

    [Fact]
    public void An_explanation_is_cut_at_2000_characters_without_breaking_a_symbol()
    {
        var record = Start();

        record.Complete(
            QuestionOutcome.Unanswerable(new string('a', 1_999) + "\U0001F600", Usage, 1), TimeSpan.Zero);

        record.Status.ShouldBe(QuestionStatus.Unanswerable);
        record.Explanation.ShouldBe(new string('a', 1_999));
        record.Sql.ShouldBeNull();
    }

    [Fact]
    public void A_structure_that_does_not_fit_during_the_call_keeps_the_usage()
    {
        var record = Start();

        record.Complete(
            QuestionOutcome.Failed(QuestionStatus.Refused, QuestionFailureCode.StructureTooLarge, Usage, 1),
            TimeSpan.Zero);

        record.Status.ShouldBe(QuestionStatus.Refused);
        record.CalledProvider.ShouldBeTrue();
        record.InputTokens.ShouldBe(100);
    }

    [Theory]
    [InlineData(QuestionStatus.ProviderFailed, QuestionFailureCode.NoCredits)]
    [InlineData(QuestionStatus.InvalidResponse, QuestionFailureCode.UnexpectedFormat)]
    [InlineData(QuestionStatus.TimedOut, null)]
    [InlineData(QuestionStatus.Cancelled, null)]
    public void Failures_carry_the_code_only_where_it_applies(QuestionStatus status, QuestionFailureCode? code)
    {
        var record = Start();

        record.Complete(QuestionOutcome.Failed(status, code, Usage, 1), TimeSpan.Zero);

        record.Status.ShouldBe(status);
        record.FailureCode.ShouldBe(code);
    }

    [Theory]
    [InlineData(QuestionStatus.Running, null)]
    [InlineData(QuestionStatus.LimitReached, QuestionFailureCode.PerDay)]
    [InlineData(QuestionStatus.Refused, QuestionFailureCode.NoModel)]
    [InlineData(QuestionStatus.ProviderFailed, null)]
    [InlineData(QuestionStatus.TimedOut, QuestionFailureCode.ProviderError)]
    public void Inconsistent_outcomes_are_rejected(QuestionStatus status, QuestionFailureCode? code)
    {
        var record = Start();

        Should.Throw<ArgumentException>(
            () => record.Complete(QuestionOutcome.Failed(status, code, Usage, 0), TimeSpan.Zero));
    }

    [Fact]
    public void The_explanation_consumption_is_added_once_to_an_answered_question()
    {
        var record = Start();
        record.Complete(QuestionOutcome.Answered("SELECT 1", Usage, 1), TimeSpan.Zero);

        record.AddExplanationUsage(new QuestionUsage(7, 3, 0.5m));

        record.InputTokens.ShouldBe(107);
        record.OutputTokens.ShouldBe(23);
        record.Cost.ShouldBe(0.5001m);
        Should.Throw<InvalidOperationException>(() => record.AddExplanationUsage(Usage));
    }

    [Fact]
    public void Only_an_answered_question_can_be_explained() =>
        Should.Throw<InvalidOperationException>(() => Start().AddExplanationUsage(Usage));

    [Fact]
    public void A_statement_longer_than_the_limit_is_rejected() =>
        Should.Throw<ArgumentException>(() => Start().Complete(
            QuestionOutcome.Answered(new string('a', 20_001), Usage, 1), TimeSpan.Zero));
}
