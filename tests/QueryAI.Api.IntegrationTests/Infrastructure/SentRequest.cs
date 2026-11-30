namespace QueryAI.Api.IntegrationTests.Infrastructure;

public sealed record SentRequest(Uri Address, string Headers, string Body);
