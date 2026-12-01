using System.Text.Json;

namespace QueryAI.Api.IntegrationTests.Conversations;

public sealed record StreamedEvent(string Name, JsonElement Data);
