using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.AiModels.Dtos;

public sealed record UsageTotalsDto(int Questions, long InputTokens, long OutputTokens, decimal Cost)
{
    public static UsageTotalsDto From(UsageTotals totals)
    {
        ArgumentNullException.ThrowIfNull(totals);
        return new UsageTotalsDto(totals.Questions, totals.InputTokens, totals.OutputTokens, totals.Cost);
    }
}
