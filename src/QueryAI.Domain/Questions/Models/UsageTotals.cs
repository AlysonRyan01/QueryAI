namespace QueryAI.Domain.Questions.Models;

public sealed record UsageTotals(int Questions, long InputTokens, long OutputTokens, decimal Cost);
