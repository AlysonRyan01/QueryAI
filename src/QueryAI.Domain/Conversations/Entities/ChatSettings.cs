namespace QueryAI.Domain.Conversations.Entities;

public sealed class ChatSettings
{
    public const short SingleId = 1;

    private ChatSettings()
    {
    }

    public short Id { get; private set; }

    public bool ExplanationEnabled { get; private set; }

    public static ChatSettings CreateDefault() => new() { Id = SingleId, ExplanationEnabled = true };

    public void SetExplanation(bool enabled) => ExplanationEnabled = enabled;
}
