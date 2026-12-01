using QueryAI.Application.Conversations.Dtos;
using QueryAI.Application.Conversations.Models;
using QueryAI.Application.Conversations.Requests;
using QueryAI.Application.Querying.Dtos;
using QueryAI.Application.Tests.Fakes;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Conversations.Enums;
using QueryAI.Domain.Querying.Enums;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Questions.Enums;

namespace QueryAI.Application.Tests.Conversations;

public sealed class ChatServiceTests : IDisposable
{
    private readonly ChatFixture _fixture = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _fixture.Dispose();

    private static string[] Names(IEnumerable<ChatEvent> events) => events.Select(e => e.Name).ToArray();

    private static T Data<T>(IEnumerable<ChatEvent> events, string name) =>
        (T)events.Single(e => e.Name == name).Data;

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task An_invalid_message_produces_no_events(string? question)
    {
        var connection = _fixture.Connection();

        var result = await _fixture.Chat().StartAsync(new StartConversationRequest(connection.Id, question), Ct);

        result.Error!.Code.ShouldBe("validation_failed");
        _fixture.Conversations.Conversations.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unknown_connections_other_databases_and_unknown_conversations_are_refused_first()
    {
        var other = _fixture.Connection(DatabaseKind.SqlServer);

        (await _fixture.Chat().StartAsync(new StartConversationRequest(Guid.NewGuid(), "oi"), Ct)).Error!.Code
            .ShouldBe("connection_not_found");
        (await _fixture.Chat().StartAsync(new StartConversationRequest(other.Id, "oi"), Ct)).Error!.Code
            .ShouldBe("querying_not_supported");
        (await _fixture.Chat().ContinueAsync(Guid.NewGuid(), new SendMessageRequest("oi"), Ct)).Error!.Code
            .ShouldBe("conversation_not_found");
        _fixture.Conversations.Conversations.ShouldBeEmpty();
        _fixture.Ai.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_message_produces_statement_result_and_explanation_in_order()
    {
        _fixture.Answering();

        var events = await _fixture.StartAsync("quantos clientes?");

        Names(events).ShouldBe(["started", "statement", "result", "explanation", "done"]);
        var conversation = _fixture.Conversations.Conversations.ShouldHaveSingleItem();
        var exchange = _fixture.Conversations.Exchanges.ShouldHaveSingleItem();
        var started = Data<ChatStartedDto>(events, "started");
        started.ShouldBe(new ChatStartedDto(conversation.Id, exchange.Id, "quantos clientes?"));
        var statement = Data<ChatStatementDto>(events, "statement");
        statement.Status.ShouldBe(QuestionStatus.Answered);
        statement.Sql.ShouldBe(ChatFixture.Sql);
        statement.QuestionId.ShouldBe(_fixture.Questions.Records.Single().Id);
        Data<ExecutionResultDto>(events, "result").Rows.Count.ShouldBe(2);
        var explanation = Data<ChatExplanationDto>(events, "explanation");
        explanation.Status.ShouldBe(ExplanationStatus.Generated);
        explanation.Text.ShouldBe("EXPLICACAO");
        explanation.RowsExplained.ShouldBe(2);
        explanation.Partial.ShouldBeFalse();
        var done = Data<ChatDoneDto>(events, "done");
        done.Status.ShouldBe(ExchangeStatus.Completed);
        done.InputTokens.ShouldBe(40);

        exchange.Status.ShouldBe(ExchangeStatus.Completed);
        exchange.Explanation.ShouldBe("EXPLICACAO");
        exchange.RowCount.ShouldBe(2);
        exchange.InputTokens.ShouldBe(40);
        exchange.ModelId.ShouldBe("p/m");
        exchange.QueryRecordId.ShouldBe(_fixture.Queries.Records.Single().Id);
        _fixture.Queries.Records.Single().QuestionId.ShouldBe(_fixture.Questions.Records.Single().Id);
        _fixture.Questions.Records.ShouldHaveSingleItem().InputTokens.ShouldBe(40);
        _fixture.Ai.Requests.Count.ShouldBe(4);
    }

    [Fact]
    public async Task The_exchange_is_saved_before_the_first_call_and_after_each_stage()
    {
        _fixture.Answering();
        var savedBeforeCalling = new List<(ExchangeStatus Status, int Saves)>();
        _fixture.Ai.WhileCalling = () => savedBeforeCalling.Add(
            (_fixture.Conversations.Exchanges.Single().Status, _fixture.UnitOfWork.SaveCount));
        var savesAtResult = 0;
        _fixture.Executor.WhileExecuting = () => savesAtResult = _fixture.UnitOfWork.SaveCount;

        await _fixture.StartAsync("oi");

        savedBeforeCalling[0].Status.ShouldBe(ExchangeStatus.Pending);
        savedBeforeCalling[0].Saves.ShouldBeGreaterThanOrEqualTo(1);
        savesAtResult.ShouldBeGreaterThan(savedBeforeCalling[0].Saves);
        _fixture.UnitOfWork.SaveCount.ShouldBeGreaterThan(savesAtResult + 1);
    }

    [Fact]
    public async Task A_refused_execution_is_not_explained()
    {
        _fixture.Answering();
        _fixture.Validator.Rejection = Rejections.ColumnBlocked("loja.clientes.email");

        var events = await _fixture.StartAsync("e-mails");

        Names(events).ShouldBe(["started", "statement", "result", "done"]);
        var exchange = _fixture.Conversations.Exchanges.Single();
        exchange.Status.ShouldBe(ExchangeStatus.Rejected);
        exchange.Message!.ShouldContain("loja.clientes.email");
        exchange.ExplanationStatus.ShouldBe(ExplanationStatus.None);
        _fixture.Ai.Requests.Count.ShouldBe(3);
    }

    [Fact]
    public async Task A_database_error_is_shown_but_never_saved()
    {
        _fixture.Answering();
        _fixture.Executor.Result = ExecutionResult.Unsuccessful(
            ExecutionStatus.Failed, TimeSpan.Zero, "invalid input: \"VALOR-DO-BANCO\"");

        var events = await _fixture.StartAsync("oi");

        Data<ExecutionResultDto>(events, "result").Message!.ShouldContain("VALOR-DO-BANCO");
        var exchange = _fixture.Conversations.Exchanges.Single();
        exchange.Status.ShouldBe(ExchangeStatus.ExecutionFailed);
        exchange.Message!.ShouldNotContain("VALOR-DO-BANCO");
        _fixture.Ai.Requests.Count.ShouldBe(3);
    }

    [Fact]
    public async Task A_statement_that_times_out_ends_the_exchange()
    {
        _fixture.Answering();
        _fixture.Executor.Result = ExecutionResult.Unsuccessful(ExecutionStatus.TimedOut, TimeSpan.Zero);

        await _fixture.StartAsync("oi");

        _fixture.Conversations.Exchanges.Single().Status.ShouldBe(ExchangeStatus.TimedOut);
    }

    [Fact]
    public async Task An_empty_result_needs_no_explanation_call()
    {
        _fixture.Answering();
        _fixture.Executor.Result = ExecutionResult.Succeeded(["id"], [], truncated: false, TimeSpan.Zero);

        var events = await _fixture.StartAsync("oi");

        Data<ChatExplanationDto>(events, "explanation").Status.ShouldBe(ExplanationStatus.NoRows);
        _fixture.Conversations.Exchanges.Single().ExplanationStatus.ShouldBe(ExplanationStatus.NoRows);
        _fixture.Ai.Requests.Count.ShouldBe(3);
    }

    [Fact]
    public async Task With_the_explanation_disabled_no_row_leaves()
    {
        _fixture.Answering();
        var settings = QueryAI.Domain.Conversations.Entities.ChatSettings.CreateDefault();
        settings.SetExplanation(false);
        _fixture.Settings.Add(settings);

        var events = await _fixture.StartAsync("oi");

        Names(events).ShouldBe(["started", "statement", "result", "explanation", "done"]);
        var explanation = Data<ChatExplanationDto>(events, "explanation");
        explanation.Status.ShouldBe(ExplanationStatus.Disabled);
        explanation.Message.ShouldBe("Explicação desligada.");
        _fixture.Conversations.Exchanges.Single().ExplanationStatus.ShouldBe(ExplanationStatus.Disabled);
        _fixture.Ai.Requests.Count.ShouldBe(3);
        _fixture.Questions.Records.Single().InputTokens.ShouldBe(30);
    }

    [Fact]
    public async Task An_off_topic_message_ends_after_the_statement_stage()
    {
        _fixture.Model();
        _fixture.Ai.ReplyTables("none").ReplyText("pronto");

        var events = await _fixture.StartAsync("qual a capital da França?");

        Names(events).ShouldBe(["started", "statement", "done"]);
        Data<ChatStatementDto>(events, "statement").Message
            .ShouldBe("Só respondo perguntas sobre os dados desta conexão.");
        var exchange = _fixture.Conversations.Exchanges.Single();
        exchange.Status.ShouldBe(ExchangeStatus.OffTopic);
        exchange.Sql.ShouldBeNull();
        _fixture.Executor.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_refused_question_is_still_part_of_the_conversation()
    {
        var events = await _fixture.StartAsync("oi");

        Data<ChatStatementDto>(events, "statement").Code.ShouldBe("no_model");
        _fixture.Conversations.Exchanges.Single().Status.ShouldBe(ExchangeStatus.Refused);
    }

    [Fact]
    public async Task An_explanation_failure_keeps_the_result()
    {
        _fixture.Model();
        _fixture.Ai.ReplyTables("loja.clientes").ReplyText("pronto").ReplySql(ChatFixture.Sql).ReplyText("solto");

        var events = await _fixture.StartAsync("oi");

        Data<ChatExplanationDto>(events, "explanation").Status.ShouldBe(ExplanationStatus.Unavailable);
        var exchange = _fixture.Conversations.Exchanges.Single();
        exchange.Status.ShouldBe(ExchangeStatus.Completed);
        exchange.ExplanationStatus.ShouldBe(ExplanationStatus.Unavailable);
    }

    [Fact]
    public async Task Cancelling_during_the_generation_saves_the_exchange_with_the_consumption()
    {
        _fixture.Model();
        _fixture.Ai.ReplyTables("loja.clientes").Hang();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _fixture.Ai.WhileCalling = () =>
        {
            if (_fixture.Ai.Requests.Count == 2)
            {
                cancellation.Cancel();
            }
        };

        await Should.ThrowAsync<OperationCanceledException>(
            () => _fixture.StartAsync("oi", cancellation.Token));

        var exchange = _fixture.Conversations.Exchanges.Single();
        exchange.Status.ShouldBe(ExchangeStatus.Cancelled);
        exchange.InputTokens.ShouldBe(10);
        _fixture.Executor.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Cancelling_during_the_execution_keeps_the_statement()
    {
        _fixture.Answering();
        _fixture.Executor.NeverAnswers = true;
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _fixture.Executor.WhileExecuting = cancellation.Cancel;

        await Should.ThrowAsync<OperationCanceledException>(
            () => _fixture.StartAsync("oi", cancellation.Token));

        var exchange = _fixture.Conversations.Exchanges.Single();
        exchange.Status.ShouldBe(ExchangeStatus.Cancelled);
        exchange.Sql.ShouldBe(ChatFixture.Sql);
        _fixture.Ai.Requests.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Cancelling_during_the_explanation_keeps_the_result()
    {
        _fixture.Model();
        _fixture.Ai.ReplyTables("loja.clientes").ReplyText("pronto").ReplySql(ChatFixture.Sql).Hang();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _fixture.Ai.WhileCalling = () =>
        {
            if (_fixture.Ai.Requests.Count == 4)
            {
                cancellation.Cancel();
            }
        };

        await Should.ThrowAsync<OperationCanceledException>(
            () => _fixture.StartAsync("oi", cancellation.Token));

        var exchange = _fixture.Conversations.Exchanges.Single();
        exchange.Status.ShouldBe(ExchangeStatus.Completed);
        exchange.ExplanationStatus.ShouldBe(ExplanationStatus.Cancelled);
    }

    [Fact]
    public async Task Abandoning_the_stream_saves_what_exists()
    {
        _fixture.Answering();
        var connection = _fixture.Connection();
        var stream = (await _fixture.Chat().StartAsync(new StartConversationRequest(connection.Id, "oi"), Ct)).Value;

        await foreach (var chatEvent in stream.Events)
        {
            if (chatEvent.Name == "statement")
            {
                break;
            }
        }

        var exchange = _fixture.Conversations.Exchanges.Single();
        exchange.Status.ShouldBe(ExchangeStatus.Cancelled);
        exchange.Sql.ShouldBe(ChatFixture.Sql);
        _fixture.Executor.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task An_unexpected_failure_is_reported_as_an_event()
    {
        _fixture.Answering();
        _fixture.Executor.Failure = new InvalidOperationException("DETALHE-INTERNO");

        var events = await _fixture.StartAsync("oi");

        Names(events).ShouldBe(["started", "statement", "failed"]);
        var failed = Data<ChatFailedDto>(events, "failed");
        failed.Code.ShouldBe("internal_error");
        failed.Message.ShouldNotContain("DETALHE-INTERNO");
        _fixture.Conversations.Exchanges.Single().Status.ShouldBe(ExchangeStatus.ExecutionFailed);
    }

    [Fact]
    public async Task A_conversation_continues_with_new_exchanges()
    {
        _fixture.Answering();
        await _fixture.StartAsync("primeira");
        var conversation = _fixture.Conversations.Conversations.Single();
        _fixture.Clock.UtcNow = _fixture.Clock.UtcNow.AddMinutes(2);
        _fixture.Answers();

        var events = await _fixture.ContinueAsync(conversation.Id, "segunda");

        Data<ChatStartedDto>(events, "started").ConversationId.ShouldBe(conversation.Id);
        _fixture.Conversations.Exchanges.Count.ShouldBe(2);
        conversation.Title.ShouldBe("primeira");
        conversation.UpdatedAtUtc.ShouldBe(_fixture.Clock.UtcNow);
    }

    [Fact]
    public async Task A_conversation_deleted_while_answering_ends_with_a_failure_event()
    {
        _fixture.Answering();
        _fixture.Ai.WhileCalling = () =>
        {
            if (_fixture.Ai.Requests.Count == 4)
            {
                _fixture.UnitOfWork.ThrowOnSave =
                    new QueryAI.Application.Abstractions.Persistence.Exceptions.ConcurrencyConflictException(
                        "removida", new InvalidOperationException());
            }
        };

        var events = await _fixture.StartAsync("oi");

        Names(events).ShouldBe(["started", "statement", "result", "failed"]);
    }

    [Fact]
    public async Task The_log_identifies_the_conversation_without_content()
    {
        _fixture.Answering();
        _fixture.Executor.Result = ExecutionResult.Succeeded(
            ["nome"], [["VALOR-DE-LINHA"]], truncated: false, TimeSpan.Zero);

        await _fixture.StartAsync("PERGUNTA-SIGILOSA");

        var conversationId = _fixture.Conversations.Conversations.Single().Id.ToString();
        _fixture.Logger.Messages.ShouldContain(m => m.Contains(conversationId));
        var text = string.Join('\n', _fixture.Logger.Messages);
        text.ShouldNotContain("PERGUNTA-SIGILOSA");
        text.ShouldNotContain("EXPLICACAO");
        text.ShouldNotContain("VALOR-DE-LINHA");
    }
}
