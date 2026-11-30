using System.Net;
using Microsoft.Extensions.Options;
using QueryAI.Api.Options;
using QueryAI.Api.Validations;
using QueryAI.Application.Questions.Settings;
using QueryAI.Application.Setup.Settings;
using QueryAI.Infrastructure.Ai.Settings;
using QueryAI.Infrastructure.Security.Settings;

namespace QueryAI.Api.Setup;

internal static class OptionsRegistration
{
    public static IServiceCollection AddQueryAIOptions(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>()
            .Configure<IConfiguration>((o, c) =>
            {
                o.ConnectionStringOverride = c.GetConnectionString("Default");
                o.Host = c["POSTGRES_HOST"] ?? o.Host;
                o.Port = int.TryParse(c["POSTGRES_PORT"], out var port) ? port : o.Port;
                o.Database = c["POSTGRES_DB"] ?? o.Database;
                o.Username = c["POSTGRES_USER"] ?? o.Username;
                o.Password = c["POSTGRES_PASSWORD"];
            })
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<DatabaseOptions>, DatabaseOptionsValidator>();

        services.AddOptions<CredentialEncryptionSettings>()
            .Configure<IConfiguration>((o, c) => o.Key = c["QUERYAI_ENCRYPTION_KEY"])
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<CredentialEncryptionSettings>, CredentialEncryptionSettingsValidator>();

        services.AddOptions<AccountResetSettings>()
            .Configure<IConfiguration>((o, c) =>
                o.ResetAccount = bool.TryParse(c["QUERYAI_RESET_ACCOUNT"], out var reset) && reset);

        services.AddOptions<SecurityOptions>()
            .Configure<IConfiguration>((o, c) =>
            {
                o.TrustedProxies = string.IsNullOrWhiteSpace(c["QUERYAI_TRUSTED_PROXIES"])
                    ? SecurityOptions.DefaultTrustedProxies
                    : c["QUERYAI_TRUSTED_PROXIES"]!;
                o.SessionIdleHours = int.TryParse(c["QUERYAI_SESSION_IDLE_HOURS"], out var hours) ? hours : o.SessionIdleHours;
                o.AllowInsecureHttp = bool.TryParse(c["QUERYAI_ALLOW_INSECURE_HTTP"], out var insecure) && insecure;
                o.LoginRateLimitPerMinute = int.TryParse(c["QUERYAI_LOGIN_RATE_LIMIT_PER_MINUTE"], out var limit) ? limit : o.LoginRateLimitPerMinute;
            })
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<SecurityOptions>, SecurityOptionsValidator>();

        services.AddOptions<OpenRouterSettings>()
            .Configure<IConfiguration>((o, c) =>
            {
                var key = c["QUERYAI_OPENROUTER_API_KEY"];
                o.ApiKey = OptionsValidation.IsMissingOrPlaceholder(key) ? null : key!.Trim();
                o.BaseUrl = string.IsNullOrWhiteSpace(c["QUERYAI_OPENROUTER_BASE_URL"])
                    ? OpenRouterSettings.DefaultBaseUrl
                    : c["QUERYAI_OPENROUTER_BASE_URL"]!.Trim().TrimEnd('/');
                o.AllowDataCollection =
                    bool.TryParse(c["QUERYAI_AI_ALLOW_DATA_COLLECTION"], out var allowed) && allowed;
            })
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<OpenRouterSettings>, OpenRouterSettingsValidator>();

        services.AddOptions<QuestionLimitSettings>()
            .Configure<IConfiguration>((o, c) =>
            {
                o.QuestionsPerMinute = Number(c, "QUERYAI_AI_QUESTIONS_PER_MINUTE", o.QuestionsPerMinute);
                o.QuestionsPerDay = Number(c, "QUERYAI_AI_QUESTIONS_PER_DAY", o.QuestionsPerDay);
                o.MaxContextCharacters = Number(c, "QUERYAI_AI_MAX_CONTEXT_CHARS", o.MaxContextCharacters);
                o.MaxOutputTokens = Number(c, "QUERYAI_AI_MAX_OUTPUT_TOKENS", o.MaxOutputTokens);
                o.MaxToolRounds = Number(c, "QUERYAI_AI_MAX_TOOL_ROUNDS", o.MaxToolRounds);
            })
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<QuestionLimitSettings>, QuestionLimitSettingsValidator>();
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<QuestionLimitSettings>>().Value);

        services.AddOptions<ApiDocsOptions>()
            .Configure<IConfiguration>((o, c) =>
                o.Enabled = bool.TryParse(c["QUERYAI_ENABLE_API_DOCS"], out var enabled) && enabled);

        return services;
    }

    private static int Number(IConfiguration configuration, string name, int fallback) =>
        int.TryParse(configuration[name], out var value) ? value : fallback;

    public static IReadOnlyList<IPNetwork> ParseNetworks(string value) =>
        value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(entry => entry.Contains('/', StringComparison.Ordinal)
                ? IPNetwork.Parse(entry)
                : new IPNetwork(IPAddress.Parse(entry), IPAddress.Parse(entry).AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128))
            .ToList();
}
