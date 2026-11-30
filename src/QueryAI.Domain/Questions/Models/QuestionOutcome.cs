using QueryAI.Domain.Questions.Enums;

namespace QueryAI.Domain.Questions.Models;

public sealed record QuestionOutcome(
    QuestionStatus Status,
    QuestionFailureCode? FailureCode,
    string? Sql,
    string? Explanation,
    QuestionUsage Usage,
    int ToolRounds)
{
    public static QuestionOutcome Answered(string sql, QuestionUsage usage, int toolRounds) =>
        new(QuestionStatus.Answered, null, sql, null, usage, toolRounds);

    public static QuestionOutcome Unanswerable(string explanation, QuestionUsage usage, int toolRounds) =>
        new(QuestionStatus.Unanswerable, null, null, explanation, usage, toolRounds);

    public static QuestionOutcome Failed(
        QuestionStatus status, QuestionFailureCode? code, QuestionUsage usage, int toolRounds) =>
        new(status, code, null, null, usage, toolRounds);

    public static QuestionOutcome Cancelled(QuestionUsage usage, int toolRounds) =>
        Failed(QuestionStatus.Cancelled, null, usage, toolRounds);
}
