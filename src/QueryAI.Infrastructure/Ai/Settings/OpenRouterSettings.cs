namespace QueryAI.Infrastructure.Ai.Settings;

public sealed class OpenRouterSettings
{
    public const string DefaultBaseUrl = "https://openrouter.ai/api/v1";

    public string? ApiKey { get; set; }

    public string BaseUrl { get; set; } = DefaultBaseUrl;

    public bool AllowDataCollection { get; set; }
}
