namespace QueryAI.Application.Questions.Models;

public sealed record QuestionContext(
    Action<Guid>? RecordCreated = null, IReadOnlyList<PreviousExchange>? History = null);
