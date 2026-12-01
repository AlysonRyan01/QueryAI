namespace QueryAI.Application.Questions.Models;

public sealed record SqlAnswer(string? Sql, string? Explanation, bool OffTopic = false);
