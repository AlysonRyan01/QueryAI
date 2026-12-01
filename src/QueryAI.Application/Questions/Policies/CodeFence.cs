namespace QueryAI.Application.Questions.Policies;

public static class CodeFence
{
    private const string Fence = "```";

    public static string Remove(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var text = content.Trim();
        if (!text.StartsWith(Fence, StringComparison.Ordinal) || !text.EndsWith(Fence, StringComparison.Ordinal))
        {
            return text;
        }

        var start = text.IndexOf('\n', StringComparison.Ordinal);
        return start < 0 || start >= text.Length - Fence.Length
            ? text
            : text[(start + 1)..^Fence.Length];
    }
}
