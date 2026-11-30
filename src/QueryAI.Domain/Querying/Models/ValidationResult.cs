namespace QueryAI.Domain.Querying.Models;

public sealed record ValidationResult(ValidatedStatement? Accepted, Rejection? Rejection)
{
    public static ValidationResult Accept(ValidatedStatement statement) => new(statement, Rejection: null);

    public static ValidationResult Reject(Rejection rejection) => new(Accepted: null, rejection);
}
