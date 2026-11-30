namespace QueryAI.Infrastructure.Tests.Ai;

internal sealed record CapturedRequest(
    HttpMethod Method, Uri Address, IReadOnlyDictionary<string, string> Headers, string Body);
