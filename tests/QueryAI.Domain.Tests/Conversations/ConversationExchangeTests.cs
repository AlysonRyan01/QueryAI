using QueryAI.Domain.Conversations.Entities;
using QueryAI.Domain.Conversations.Enums;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Domain.Tests.Conversations;

public sealed class ConversationExchangeTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly QuestionUsage Usage = new(10, 5, 0.001m);

    private static ConversationExchange Start(string question = "quantos?") =>
        ConversationExchange.Start(Guid.NewGuid(), question, Now);

    private static ConversationExchange Completed(int rows = 3)
    {
        var exchange = Start();
        exchange.RecordStatement("SELECT 1", "p/m", Guid.NewGuid(), Usage);
        exchange.Complete(Guid.NewGuid(), rows, truncated: false);
        return exchange;
    }

    [Fact]
    public void A_new_exchange_is_pending()
    {
        var exchange = Start();

        exchange.Status.ShouldBe(ExchangeStatus.Pending);
        exchange.ExplanationStatus.ShouldBe(ExplanationStatus.None);
        exchange.InputTokens.ShouldBe(0);
        exchange.Cost.ShouldBe(0m);
        exchange.ResultTruncated.ShouldBeFalse();
        exchange.CreatedAtUtc.ShouldBe(Now);
    }

    [Fact]
    public void The_question_is_limited_and_storable()
    {
        Should.Throw<ArgumentException>(() => Start(" "));
        Should.Throw<ArgumentException>(() => Start(new string('a', 2_001)));
        Start("oi\0").Question.ShouldBe("oi\uFFFD");
    }

    [Fact]
    public void A_completed_exchange_keeps_the_statement_and_the_row_count()
    {
        var exchange = Completed(rows: 7);

        exchange.Status.ShouldBe(ExchangeStatus.Completed);
        exchange.Sql.ShouldBe("SELECT 1");
        exchange.RowCount.ShouldBe(7);
        exchange.ModelId.ShouldBe("p/m");
        exchange.QuestionRecordId.ShouldNotBeNull();
        exchange.QueryRecordId.ShouldNotBeNull();
        exchange.InputTokens.ShouldBe(10);
    }

    [Theory]
    [InlineData(ExchangeStatus.Unanswerable)]
    [InlineData(ExchangeStatus.OffTopic)]
    [InlineData(ExchangeStatus.Refused)]
    [InlineData(ExchangeStatus.LimitReached)]
    [InlineData(ExchangeStatus.ProviderFailed)]
    [InlineData(ExchangeStatus.InvalidResponse)]
    [InlineData(ExchangeStatus.TimedOut)]
    [InlineData(ExchangeStatus.Cancelled)]
    public void An_exchange_can_end_without_a_statement(ExchangeStatus status)
    {
        var exchange = Start();

        exchange.Conclude(status, "motivo\0");

        exchange.Status.ShouldBe(status);
        exchange.Message.ShouldBe("motivo\uFFFD");
        exchange.Sql.ShouldBeNull();
        Should.Throw<InvalidOperationException>(() => exchange.Conclude(status, null));
    }

    [Theory]
    [InlineData(ExchangeStatus.Completed)]
    [InlineData(ExchangeStatus.Rejected)]
    [InlineData(ExchangeStatus.ExecutionFailed)]
    [InlineData(ExchangeStatus.Pending)]
    public void Statuses_that_need_a_statement_are_refused_without_one(ExchangeStatus status) =>
        Should.Throw<ArgumentException>(() => Start().Conclude(status, null));

    [Fact]
    public void A_refused_execution_keeps_the_statement_and_the_record()
    {
        var exchange = Start();
        exchange.RecordStatement("SELECT 1", "p/m", Guid.NewGuid(), Usage);
        var record = Guid.NewGuid();

        exchange.Conclude(ExchangeStatus.Rejected, "recusado", record);

        exchange.Status.ShouldBe(ExchangeStatus.Rejected);
        exchange.Sql.ShouldBe("SELECT 1");
        exchange.QueryRecordId.ShouldBe(record);
        exchange.RowCount.ShouldBeNull();
        Should.Throw<InvalidOperationException>(() => exchange.Complete(Guid.NewGuid(), 1, false));
    }

    [Fact]
    public void A_generated_explanation_keeps_the_text_the_rows_and_adds_the_usage()
    {
        var exchange = Completed();

        exchange.Explain(ExplanationStatus.Generated, "texto", 3);
        exchange.AddUsage(Usage);

        exchange.Explanation.ShouldBe("texto");
        exchange.RowsExplained.ShouldBe(3);
        exchange.InputTokens.ShouldBe(20);
        exchange.Cost.ShouldBe(0.002m);
        Should.Throw<InvalidOperationException>(
            () => exchange.Explain(ExplanationStatus.Disabled, null, null));
    }

    [Theory]
    [InlineData(ExplanationStatus.Disabled)]
    [InlineData(ExplanationStatus.NoRows)]
    [InlineData(ExplanationStatus.Unavailable)]
    [InlineData(ExplanationStatus.Cancelled)]
    public void Other_explanation_states_keep_no_text(ExplanationStatus status)
    {
        var exchange = Completed();

        exchange.Explain(status, "ignorado", 9);

        exchange.ExplanationStatus.ShouldBe(status);
        exchange.Explanation.ShouldBeNull();
        exchange.RowsExplained.ShouldBeNull();
    }

    [Fact]
    public void Only_a_completed_exchange_can_be_explained() =>
        Should.Throw<InvalidOperationException>(
            () => Start().Explain(ExplanationStatus.Disabled, null, null));

    [Fact]
    public void A_generated_explanation_needs_text_within_the_limit()
    {
        Should.Throw<ArgumentException>(() => Completed().Explain(ExplanationStatus.Generated, " ", 1));
        Should.Throw<ArgumentException>(
            () => Completed().Explain(ExplanationStatus.Generated, new string('a', 4_001), 1));
        Should.Throw<ArgumentException>(() => Completed().Explain(ExplanationStatus.None, null, null));
    }
}
