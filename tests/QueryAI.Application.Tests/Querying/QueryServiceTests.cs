using QueryAI.Application.Querying.Requests;
using QueryAI.Application.Querying.Services;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Querying.Enums;
using QueryAI.Domain.Querying.Errors;

namespace QueryAI.Application.Tests.Querying;

public sealed class QueryServiceTests
{
    private const string Password = "Senha-Do-Banco-123";
    private const string Statement = "select id from loja.clientes";
    private readonly InMemoryDatabaseConnectionRepository _connections = new();
    private readonly InMemoryDatabaseStructureRepository _structures = new();
    private readonly InMemoryQueryRecordRepository _records = new();
    private readonly InMemoryQuestionRecordRepository _questions = new();
    private readonly FakeSqlValidator _validator = new();
    private readonly FakeSqlExecutor _executor = new();
    private readonly FakeCredentialProtector _protector = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly FakeClock _clock = new();
    private readonly RecordingLogger<QueryService> _logger = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private QueryService Service(TimeSpan? timeout = null) =>
        new(_connections, _structures, _records, _questions, [_validator], [_executor], _protector, _uow, _currentUser, _clock,
            new QueryMetrics(), _logger)
        {
            Timeout = timeout ?? TimeSpan.FromSeconds(5),
        };

    private DatabaseConnection Saved(DatabaseKind kind = DatabaseKind.PostgreSql, bool read = true)
    {
        var access = new ConnectionAccess(kind, "db.local", 5432, "loja", "leitor", false);
        var connection = DatabaseConnection.Create("Loja", null, access, _clock.UtcNow);
        connection.SetPassword(_protector.Protect(Password, connection.Id));
        if (read)
        {
            connection.MarkStructureRead(_clock.UtcNow);
        }

        _connections.Add(connection);
        return connection;
    }

    private Task<QueryAI.Domain.Common.Results.Result<QueryAI.Application.Querying.Dtos.ExecutionResultDto>> RunAsync(
        Guid connectionId, string? statement = Statement) =>
        Service().ExecuteAsync(connectionId, new ExecuteStatementRequest(statement), Ct);

    [Fact]
    public async Task The_record_is_saved_as_running_before_executing_and_completed_after()
    {
        var connection = Saved();
        var statusWhileExecuting = ExecutionStatus.Succeeded;
        var savesBeforeExecuting = 0;
        _executor.WhileExecuting = () =>
        {
            statusWhileExecuting = _records.Records.Single().Status;
            savesBeforeExecuting = _uow.SaveCount;
        };

        var result = await RunAsync(connection.Id);

        statusWhileExecuting.ShouldBe(ExecutionStatus.Running);
        savesBeforeExecuting.ShouldBe(1);
        var record = _records.Records.ShouldHaveSingleItem();
        record.Status.ShouldBe(ExecutionStatus.Succeeded);
        record.RowCount.ShouldBe(2);
        record.Statement.ShouldBe(Statement);
        record.ExecutedStatement.ShouldBe("REWRITTEN " + Statement);
        record.UserId.ShouldBe(_currentUser.UserId);
        record.ConnectionName.ShouldBe("Loja");
        _uow.SaveCount.ShouldBe(2);
        result.Value.RecordId.ShouldBe(record.Id);
        result.Value.Status.ShouldBe(ExecutionStatus.Succeeded);
        result.Value.Rows.Count.ShouldBe(2);
        result.Value.ExecutedStatement.ShouldBe("REWRITTEN " + Statement);
        _executor.Calls.ShouldHaveSingleItem().Password.ShouldBe(Password);
    }

    private QueryAI.Domain.Questions.Entities.QuestionRecord Question(
        Guid connectionId, string sql = Statement, bool answered = true)
    {
        var question = QueryAI.Domain.Questions.Entities.QuestionRecord.Start(
            connectionId, "Loja", null, "pergunta", "provedor/modelo", _clock.UtcNow);
        if (answered)
        {
            question.Complete(
                QueryAI.Domain.Questions.Models.QuestionOutcome.Answered(
                    sql, QueryAI.Domain.Questions.Models.QuestionUsage.None, 1),
                TimeSpan.Zero);
        }

        _questions.Add(question);
        return question;
    }

    [Fact]
    public async Task The_execution_of_a_generated_statement_is_linked_to_the_question()
    {
        var connection = Saved();
        var question = Question(connection.Id);

        await Service().ExecuteAsync(connection.Id, new ExecuteStatementRequest(Statement, question.Id), Ct);

        _records.Records.ShouldHaveSingleItem().QuestionId.ShouldBe(question.Id);
    }

    [Theory]
    [InlineData("other_connection")]
    [InlineData("other_statement")]
    [InlineData("not_answered")]
    [InlineData("unknown")]
    public async Task A_link_that_does_not_match_is_ignored(string scenario)
    {
        var connection = Saved();
        var questionId = scenario switch
        {
            "other_connection" => Question(Guid.NewGuid()).Id,
            "other_statement" => Question(connection.Id, "select 2").Id,
            "not_answered" => Question(connection.Id, answered: false).Id,
            _ => Guid.NewGuid(),
        };

        var result = await Service().ExecuteAsync(
            connection.Id, new ExecuteStatementRequest(Statement, questionId), Ct);

        result.Value.Status.ShouldBe(ExecutionStatus.Succeeded);
        _records.Records.ShouldHaveSingleItem().QuestionId.ShouldBeNull();
    }

    [Fact]
    public async Task The_log_has_the_statement_and_never_the_data()
    {
        var connection = Saved();
        _executor.Result = QueryAI.Domain.Querying.Models.ExecutionResult.Succeeded(
            ["segredo"], [["VALOR-DE-RESULTADO"]], truncated: false, TimeSpan.Zero);

        await RunAsync(connection.Id);

        var line = _logger.Messages.ShouldHaveSingleItem();
        line.ShouldContain(connection.Id.ToString());
        line.ShouldContain("REWRITTEN");
        line.ShouldContain("rows=1");
        line.ShouldNotContain("VALOR-DE-RESULTADO");
        line.ShouldNotContain(Password);
    }

    [Fact]
    public async Task A_rejected_statement_is_recorded_and_never_executed()
    {
        var connection = Saved();
        _validator.Rejection = Rejections.NotReadOnly();

        var result = await RunAsync(connection.Id, "delete from loja.clientes");

        result.Value.Status.ShouldBe(ExecutionStatus.Rejected);
        result.Value.Rejection!.Code.ShouldBe("not_read_only");
        result.Value.ExecutedStatement.ShouldBeNull();
        var record = _records.Records.ShouldHaveSingleItem();
        record.Status.ShouldBe(ExecutionStatus.Rejected);
        record.RejectionCode.ShouldBe(RejectionCode.NotReadOnly);
        record.ExecutedStatement.ShouldBeNull();
        _executor.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_structure_never_read_is_rejected_without_validating()
    {
        var connection = Saved(read: false);

        var result = await RunAsync(connection.Id);

        result.Value.Rejection!.Code.ShouldBe("structure_never_read");
        _validator.Calls.ShouldBeEmpty();
        _records.Records.ShouldHaveSingleItem().Status.ShouldBe(ExecutionStatus.Rejected);
    }

    [Fact]
    public async Task An_unreadable_password_is_recorded_without_connecting()
    {
        var connection = Saved();
        _protector.Unreadable = true;

        var result = await RunAsync(connection.Id);

        result.Value.Status.ShouldBe(ExecutionStatus.CredentialsUnreadable);
        _executor.Calls.ShouldBeEmpty();
        _records.Records.ShouldHaveSingleItem().Status.ShouldBe(ExecutionStatus.CredentialsUnreadable);
    }

    [Fact]
    public async Task Unknown_connections_are_refused()
    {
        (await RunAsync(Guid.NewGuid())).Error!.Code.ShouldBe("connection_not_found");
        _records.Records.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_connection_without_a_validator_and_executor_is_refused()
    {
        var connection = Saved();
        var service = new QueryService(_connections, _structures, _records, _questions, [], [], _protector, _uow,
            _currentUser, _clock, new QueryMetrics(), _logger);

        var result = await service.ExecuteAsync(connection.Id, new ExecuteStatementRequest("SELECT 1"), Ct);

        result.Error!.Code.ShouldBe("querying_not_supported");
        _records.Records.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_statement_is_invalid(string? statement)
    {
        var result = await RunAsync(Saved().Id, statement);

        result.Error!.FieldErrors!.Keys.ShouldBe(["statement"]);
        _records.Records.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_statement_above_20000_characters_is_invalid()
    {
        var result = await RunAsync(Saved().Id, new string('a', 20_001));

        result.Error!.Code.ShouldBe("validation_failed");
    }

    [Fact]
    public async Task Cancelling_the_request_completes_the_record_as_cancelled()
    {
        var connection = Saved();
        _executor.NeverAnswers = true;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Should.ThrowAsync<OperationCanceledException>(() =>
            Service().ExecuteAsync(connection.Id, new ExecuteStatementRequest(Statement), cancellation.Token));

        _records.Records.ShouldHaveSingleItem().Status.ShouldBe(ExecutionStatus.Cancelled);
        _uow.SaveCount.ShouldBe(2);
    }

    [Fact]
    public async Task An_execution_that_outlives_the_deadline_times_out()
    {
        var connection = Saved();
        _executor.NeverAnswers = true;

        var result = await Service(TimeSpan.FromMilliseconds(50))
            .ExecuteAsync(connection.Id, new ExecuteStatementRequest(Statement), Ct);

        result.Value.Status.ShouldBe(ExecutionStatus.TimedOut);
        _records.Records.ShouldHaveSingleItem().Status.ShouldBe(ExecutionStatus.TimedOut);
    }

    [Fact]
    public async Task An_unexpected_failure_does_not_leave_the_record_running()
    {
        var connection = Saved();
        _executor.Failure = new InvalidOperationException("boom");

        await Should.ThrowAsync<InvalidOperationException>(() => RunAsync(connection.Id));

        _records.Records.ShouldHaveSingleItem().Status.ShouldBe(ExecutionStatus.Failed);
    }

    [Fact]
    public void The_default_deadline_is_45_seconds() =>
        new QueryService(_connections, _structures, _records, _questions, [_validator], [_executor], _protector, _uow,
                _currentUser, _clock, new QueryMetrics(), _logger)
            .Timeout.ShouldBe(TimeSpan.FromSeconds(45));
}
