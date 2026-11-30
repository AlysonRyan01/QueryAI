using QueryAI.Domain.Querying.Entities;
using QueryAI.Domain.Querying.Enums;

namespace QueryAI.Domain.Tests.Querying;

public sealed class QueryRecordTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static QueryRecord Start(string statement = "select 1", string name = "Loja") =>
        QueryRecord.Start(Guid.NewGuid(), name, Guid.NewGuid(), statement, "SELECT 1", Now);

    [Fact]
    public void A_new_record_is_running_without_results()
    {
        var record = Start();

        record.Status.ShouldBe(ExecutionStatus.Running);
        record.DurationMs.ShouldBeNull();
        record.RowCount.ShouldBeNull();
        record.Truncated.ShouldBeFalse();
        record.CreatedAtUtc.ShouldBe(Now);
    }

    [Fact]
    public void The_question_that_originated_the_statement_is_optional()
    {
        var questionId = Guid.NewGuid();

        Start().QuestionId.ShouldBeNull();
        QueryRecord.Start(Guid.NewGuid(), "Loja", null, "select 1", null, Now, questionId)
            .QuestionId.ShouldBe(questionId);
    }

    [Fact]
    public void Statement_and_name_limits_are_enforced()
    {
        Should.Throw<ArgumentException>(() => Start(statement: ""));
        Should.Throw<ArgumentException>(() => Start(statement: new string('a', 20_001)));
        Should.Throw<ArgumentException>(() => Start(name: new string('a', 81)));
        Start(statement: new string('a', 20_000)).ShouldNotBeNull();
    }

    [Fact]
    public void Success_stores_the_row_count_and_truncation()
    {
        var record = Start();

        record.Complete(ExecutionStatus.Succeeded, TimeSpan.FromMilliseconds(42), rowCount: 3, truncated: true);

        record.Status.ShouldBe(ExecutionStatus.Succeeded);
        record.DurationMs.ShouldBe(42);
        record.RowCount.ShouldBe(3);
        record.Truncated.ShouldBeTrue();
    }

    [Fact]
    public void Only_successful_records_keep_a_row_count()
    {
        var record = Start();

        record.Complete(ExecutionStatus.Failed, TimeSpan.Zero, message: "erro", rowCount: 3);

        record.RowCount.ShouldBeNull();
        record.Message.ShouldBeNull();
    }

    [Fact]
    public void Rejection_codes_belong_to_rejected_records_only()
    {
        Should.Throw<ArgumentException>(() => Start().Complete(ExecutionStatus.Rejected, TimeSpan.Zero));
        Should.Throw<ArgumentException>(
            () => Start().Complete(ExecutionStatus.Failed, TimeSpan.Zero, RejectionCode.ItemBlocked));

        var record = Start();
        record.Complete(ExecutionStatus.Rejected, TimeSpan.Zero, RejectionCode.ItemBlocked);
        record.RejectionCode.ShouldBe(RejectionCode.ItemBlocked);
    }

    [Theory]
    [InlineData(ExecutionStatus.Succeeded, true)]
    [InlineData(ExecutionStatus.Failed, true)]
    [InlineData(ExecutionStatus.TimedOut, true)]
    [InlineData(ExecutionStatus.Cancelled, true)]
    [InlineData(ExecutionStatus.Unreachable, false)]
    [InlineData(ExecutionStatus.CredentialsRejected, false)]
    [InlineData(ExecutionStatus.CredentialsUnreadable, false)]
    public void The_executed_statement_is_kept_only_when_it_may_have_reached_the_database(
        ExecutionStatus status, bool kept)
    {
        var record = Start();

        record.Complete(status, TimeSpan.Zero);

        (record.ExecutedStatement is not null).ShouldBe(kept);
    }

    [Fact]
    public void A_record_is_completed_only_once()
    {
        var record = Start();
        Should.Throw<ArgumentException>(() => record.Complete(ExecutionStatus.Running, TimeSpan.Zero));
        record.Complete(ExecutionStatus.Cancelled, TimeSpan.Zero);

        Should.Throw<InvalidOperationException>(() => record.Complete(ExecutionStatus.Succeeded, TimeSpan.Zero));
    }

    [Fact]
    public void A_null_character_is_replaced_so_the_attempt_can_be_stored()
    {
        var record = QueryRecord.Start(Guid.NewGuid(), "Loja", null, "SELECT 1 \0", null, DateTimeOffset.UnixEpoch);

        record.Statement.ShouldBe("SELECT 1 \uFFFD");
    }
}
