namespace QueryAI.Application.Querying.Requests;

public sealed record ExecuteStatementRequest(string? Statement, Guid? QuestionId = null);
