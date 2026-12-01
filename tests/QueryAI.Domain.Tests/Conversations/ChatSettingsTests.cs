using QueryAI.Domain.Conversations.Entities;

namespace QueryAI.Domain.Tests.Conversations;

public sealed class ChatSettingsTests
{
    [Fact]
    public void The_explanation_is_enabled_by_default_in_a_single_row()
    {
        var settings = ChatSettings.CreateDefault();

        settings.Id.ShouldBe(ChatSettings.SingleId);
        settings.ExplanationEnabled.ShouldBeTrue();
        settings.SetExplanation(false);
        settings.ExplanationEnabled.ShouldBeFalse();
    }
}
