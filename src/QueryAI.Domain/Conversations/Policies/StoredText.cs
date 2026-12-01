namespace QueryAI.Domain.Conversations.Policies;

public static class StoredText
{
    public static string Clean(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Replace('\0', '\uFFFD');
    }
}
