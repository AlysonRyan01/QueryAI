using QueryAI.Domain.Querying.Enums;

namespace QueryAI.Domain.Querying.Models;

public sealed record Rejection(RejectionCode Code, string Message, string? Item = null);
