using QueryAI.Domain.Common.Entities;
using QueryAI.Domain.Conversations.Policies;
using QueryAI.Domain.Querying.Entities;

namespace QueryAI.Domain.Conversations.Entities;

public sealed class Conversation : Entity
{
    public const int TitleMaxLength = 80;

    private Conversation()
    {
        ConnectionName = string.Empty;
        Title = string.Empty;
    }

    public Guid ConnectionId { get; private set; }

    public string ConnectionName { get; private set; }

    public Guid? UserId { get; private set; }

    public string Title { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static Conversation Start(
        Guid connectionId, string connectionName, Guid? userId, string firstQuestion, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionName);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstQuestion);
        if (connectionName.Length > QueryRecord.ConnectionNameMaxLength)
        {
            throw new ArgumentException("Connection name is too long.", nameof(connectionName));
        }

        return new Conversation
        {
            ConnectionId = connectionId,
            ConnectionName = connectionName,
            UserId = userId,
            Title = TitleFrom(firstQuestion),
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
    }

    public void Touch(DateTimeOffset now) => UpdatedAtUtc = now;

    private static string TitleFrom(string question)
    {
        var line = string.Join(' ', StoredText.Clean(question).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (line.Length <= TitleMaxLength)
        {
            return line;
        }

        var length = char.IsHighSurrogate(line[TitleMaxLength - 1]) ? TitleMaxLength - 1 : TitleMaxLength;
        return line[..length];
    }
}
