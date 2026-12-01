using QueryAI.Domain.Conversations.Entities;

namespace QueryAI.Application.Tests.Conversations;

public sealed class ConversationServiceTests : IDisposable
{
    private readonly ChatFixture _fixture = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _fixture.Dispose();

    private Conversation Saved(int minute, Guid? connectionId = null, string name = "Nome antigo")
    {
        var conversation = Conversation.Start(
            connectionId ?? Guid.NewGuid(), name, null, $"conversa {minute}",
            _fixture.Clock.UtcNow.AddMinutes(minute));
        _fixture.Conversations.Add(conversation);
        return conversation;
    }

    [Fact]
    public async Task The_list_is_newest_first_with_the_current_connection_name()
    {
        var connection = _fixture.Connection();
        Saved(1, connection.Id);
        Saved(2);

        var list = await _fixture.ConversationList().ListAsync(Ct);

        list.Select(c => c.Title).ShouldBe(["conversa 2", "conversa 1"]);
        list[0].ConnectionExists.ShouldBeFalse();
        list[0].ConnectionName.ShouldBe("Nome antigo");
        list[1].ConnectionExists.ShouldBeTrue();
        list[1].ConnectionName.ShouldBe(connection.Name);
    }

    [Fact]
    public async Task The_list_is_limited_to_200()
    {
        for (var minute = 0; minute < 205; minute++)
        {
            Saved(minute);
        }

        (await _fixture.ConversationList().ListAsync(Ct)).Count.ShouldBe(200);
    }

    [Fact]
    public async Task The_detail_has_the_exchanges_and_the_totals()
    {
        _fixture.Answering();
        await _fixture.StartAsync("primeira");
        var conversation = _fixture.Conversations.Conversations.Single();
        _fixture.Clock.UtcNow = _fixture.Clock.UtcNow.AddMinutes(1);
        _fixture.Answers();
        await _fixture.ContinueAsync(conversation.Id, "segunda");

        var detail = (await _fixture.ConversationList().GetAsync(conversation.Id, Ct)).Value;

        detail.Title.ShouldBe("primeira");
        detail.ConnectionExists.ShouldBeTrue();
        detail.Exchanges.Select(e => e.Question).ShouldBe(["primeira", "segunda"]);
        detail.Exchanges[0].Sql.ShouldBe(ChatFixture.Sql);
        detail.Exchanges[0].QuestionId.ShouldNotBeNull();
        detail.Exchanges[0].Explanation.ShouldBe("EXPLICACAO");
        detail.Exchanges[0].RowCount.ShouldBe(2);
        detail.InputTokens.ShouldBe(80);
        detail.Cost.ShouldBe(detail.Exchanges.Sum(e => e.Cost));
        _fixture.Ai.Requests.Count.ShouldBe(8);
    }

    [Fact]
    public async Task Removing_deletes_the_conversation_and_keeps_the_records()
    {
        _fixture.Answering();
        await _fixture.StartAsync("primeira");
        var conversation = _fixture.Conversations.Conversations.Single();

        (await _fixture.ConversationList().DeleteAsync(conversation.Id, Ct)).IsSuccess.ShouldBeTrue();

        _fixture.Conversations.Conversations.ShouldBeEmpty();
        _fixture.Conversations.Exchanges.ShouldBeEmpty();
        _fixture.Questions.Records.Count.ShouldBe(1);
        _fixture.Queries.Records.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Unknown_conversations_are_reported()
    {
        (await _fixture.ConversationList().GetAsync(Guid.NewGuid(), Ct)).Error!.Code
            .ShouldBe("conversation_not_found");
        (await _fixture.ConversationList().DeleteAsync(Guid.NewGuid(), Ct)).Error!.Code
            .ShouldBe("conversation_not_found");
    }
}
