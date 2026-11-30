using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Questions.Models;

public sealed class GenerationProgress
{
    public QuestionUsage Usage { get; private set; } = QuestionUsage.None;

    public int ToolRounds { get; private set; }

    public void Add(QuestionUsage usage) => Usage = Usage.Plus(usage);

    public void CountRound() => ToolRounds++;
}
