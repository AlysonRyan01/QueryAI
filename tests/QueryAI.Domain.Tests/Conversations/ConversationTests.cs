using QueryAI.Domain.Conversations.Entities;

namespace QueryAI.Domain.Tests.Conversations;

public sealed class ConversationTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static Conversation Start(string question, string name = "Loja") =>
        Conversation.Start(Guid.NewGuid(), name, Guid.NewGuid(), question, Now);

    [Fact]
    public void The_title_is_the_first_question_in_one_line()
    {
        var conversation = Start("  quantos\r\nclientes\t há?  ");

        conversation.Title.ShouldBe("quantos clientes há?");
        conversation.ConnectionName.ShouldBe("Loja");
        conversation.CreatedAtUtc.ShouldBe(Now);
        conversation.UpdatedAtUtc.ShouldBe(Now);
    }

    [Fact]
    public void A_long_title_is_cut_without_breaking_a_symbol()
    {
        Start(new string('a', 200)).Title.Length.ShouldBe(80);
        Start(new string('a', 79) + "\U0001F600").Title.ShouldBe(new string('a', 79));
        Start("oi\0").Title.ShouldBe("oi\uFFFD");
    }

    [Fact]
    public void A_new_exchange_updates_the_conversation()
    {
        var conversation = Start("oi");

        conversation.Touch(Now.AddMinutes(5));

        conversation.UpdatedAtUtc.ShouldBe(Now.AddMinutes(5));
    }

    [Fact]
    public void The_question_and_connection_name_are_required()
    {
        Should.Throw<ArgumentException>(() => Start("  "));
        Should.Throw<ArgumentException>(() => Start("oi", new string('a', 81)));
    }
}
