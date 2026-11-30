namespace QueryAI.Application.Questions.Settings;

public sealed class QuestionLimitSettings
{
    public int QuestionsPerMinute { get; set; } = 10;

    public int QuestionsPerDay { get; set; } = 200;

    public int MaxContextCharacters { get; set; } = 60_000;

    public int MaxOutputTokens { get; set; } = 8_000;

    public int MaxToolRounds { get; set; } = 3;
}
