using QueryAI.Application.Abstractions.Ai.Enums;
using QueryAI.Application.Conversations.Services;
using QueryAI.Application.Questions.Models;
using QueryAI.Domain.Conversations.Entities;
using QueryAI.Domain.Conversations.Enums;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Tests.Conversations;

public sealed class ConversationContextTests : IDisposable
{
    private readonly ChatFixture _fixture = new();
    private readonly Guid _conversationId = Guid.NewGuid();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _fixture.Dispose();

    private ConversationExchange Saved(int minute, string sql, ExchangeStatus status = ExchangeStatus.Completed)
    {
        var exchange = ConversationExchange.Start(
            _conversationId, $"pergunta {minute}", _fixture.Clock.UtcNow.AddMinutes(minute));
        exchange.RecordStatement(sql, "p/m", Guid.NewGuid(), QuestionUsage.None);
        if (status == ExchangeStatus.Completed)
        {
            exchange.Complete(Guid.NewGuid(), 1, false);
            exchange.Explain(ExplanationStatus.Generated, "EXPLICACAO-ANTIGA", 1);
        }
        else
        {
            exchange.Conclude(status, "motivo", Guid.NewGuid());
        }

        _fixture.Conversations.AddExchange(exchange);
        return exchange;
    }

    private Task<IReadOnlyList<PreviousExchange>> BuildAsync(Guid? current = null) =>
        _fixture.Context().BuildAsync(_fixture.Connection(), _conversationId, current ?? Guid.NewGuid(), Ct);

    [Fact]
    public async Task Only_completed_exchanges_are_included_in_order()
    {
        Saved(2, "select 2");
        Saved(1, "select 1");
        Saved(3, "select 3", ExchangeStatus.Rejected);
        Saved(4, "select 4", ExchangeStatus.ExecutionFailed);
        var current = Saved(5, "select 5");

        var history = await BuildAsync(current.Id);

        history.ShouldBe(
            [new PreviousExchange("pergunta 1", "select 1"), new PreviousExchange("pergunta 2", "select 2")]);
    }

    [Fact]
    public async Task A_statement_that_no_longer_passes_the_checks_is_left_out()
    {
        Saved(1, "select liberado");
        Saved(2, "select bloqueado");
        _fixture.Validator.Rejects =
            sql => sql.Contains("bloqueado", StringComparison.Ordinal) ? Rejections.ColumnBlocked("x") : null;

        (await BuildAsync()).ShouldHaveSingleItem().Sql.ShouldBe("select liberado");
    }

    [Fact]
    public async Task At_most_the_10_most_recent_are_kept()
    {
        for (var minute = 1; minute <= 14; minute++)
        {
            Saved(minute, $"select {minute}");
        }

        var history = await BuildAsync();

        history.Count.ShouldBe(10);
        history[0].Sql.ShouldBe("select 5");
        history[^1].Sql.ShouldBe("select 14");
    }

    [Fact]
    public async Task The_oldest_are_dropped_to_fit_10000_characters()
    {
        for (var minute = 1; minute <= 4; minute++)
        {
            Saved(minute, $"select {minute} " + new string('a', 3_000));
        }

        var history = await BuildAsync();

        history.Count.ShouldBe(3);
        history[0].Question.ShouldBe("pergunta 2");
    }

    [Fact]
    public async Task An_unusable_structure_gives_no_history()
    {
        Saved(1, "select 1");
        var connection = _fixture.Connection();
        connection.Update("Loja PostgreSql", null, connection.Access with { Database = "outro" }, _fixture.Clock.UtcNow);

        (await BuildAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task Both_generation_stages_receive_questions_and_statements_only()
    {
        _fixture.Answering();
        await _fixture.StartAsync("primeira");
        var conversation = _fixture.Conversations.Conversations.Single();
        _fixture.Clock.UtcNow = _fixture.Clock.UtcNow.AddMinutes(1);
        _fixture.Answers();

        await _fixture.ContinueAsync(conversation.Id, "e agora?");

        var requests = _fixture.Ai.Requests.Skip(4).ToList();
        requests.Count.ShouldBe(4);
        string User(int index) => requests[index].Messages.First(m => m.Role == AiMessageRole.User).Content!;
        User(0).ShouldContain("\"history\":[{\"question\":\"primeira\",\"sql\":\"select id from loja.clientes\"}]");
        User(2).ShouldContain("\"history\"");
        requests[0].Messages[0].Content!.ShouldContain("history");
        requests[2].Messages[0].Content!.ShouldContain("history");
        string.Join('\n', requests.Take(3).SelectMany(r => r.Messages).Select(m => m.Content))
            .ShouldNotContain("EXPLICACAO");
        _fixture.Ai.Requests.Take(4).SelectMany(r => r.Messages)
            .ShouldAllBe(m => m.Content == null || !m.Content.Contains("history"));
    }
}
