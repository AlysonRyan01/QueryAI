using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Questions.Models;

public sealed record GenerationResult(
    QuestionOutcome Outcome, TimeSpan? RetryAfter = null, bool OffTopic = false);
