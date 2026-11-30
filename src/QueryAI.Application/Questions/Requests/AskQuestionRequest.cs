namespace QueryAI.Application.Questions.Requests;

public sealed record AskQuestionRequest(string? Question, Guid? ModelId = null);
