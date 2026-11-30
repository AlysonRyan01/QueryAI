namespace QueryAI.Domain.Questions.Models;

public sealed record QuestionUsage(int InputTokens, int OutputTokens, decimal Cost)
{
    public static readonly QuestionUsage None = new(0, 0, 0m);

    public QuestionUsage Plus(QuestionUsage other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return new QuestionUsage(
            InputTokens + other.InputTokens, OutputTokens + other.OutputTokens, Cost + other.Cost);
    }
}
