using Microsoft.Extensions.Options;
using QueryAI.Api.IntegrationTests.Infrastructure;

namespace QueryAI.Api.IntegrationTests.Operations;

public sealed class ConfigurationValidationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Startup_fails_naming_POSTGRES_PASSWORD_when_no_connection_override()
    {
        var ex = await StartAsync(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = "",
            ["POSTGRES_PASSWORD"] = "change-me",
        });

        ex.Message.ShouldContain("POSTGRES_PASSWORD");
    }

    [Theory]
    [InlineData("")]
    [InlineData("change-me")]
    [InlineData("abc")]
    [InlineData("MDEyMzQ1Njc4OWFiY2RlZg==")]
    public async Task Startup_fails_naming_QUERYAI_ENCRYPTION_KEY_when_the_key_is_invalid(string key)
    {
        var ex = await StartAsync(new Dictionary<string, string?> { ["QUERYAI_ENCRYPTION_KEY"] = key });

        ex.Message.ShouldContain("QUERYAI_ENCRYPTION_KEY");
    }

    [Theory]
    [InlineData("QUERYAI_AI_QUESTIONS_PER_MINUTE", "0")]
    [InlineData("QUERYAI_AI_QUESTIONS_PER_DAY", "-1")]
    [InlineData("QUERYAI_AI_MAX_CONTEXT_CHARS", "999")]
    [InlineData("QUERYAI_AI_MAX_OUTPUT_TOKENS", "100001")]
    [InlineData("QUERYAI_AI_MAX_TOOL_ROUNDS", "11")]
    [InlineData("QUERYAI_OPENROUTER_BASE_URL", "ftp://provedor.test")]
    [InlineData("QUERYAI_OPENROUTER_BASE_URL", "https://usuario:senha@provedor.test")]
    public async Task Startup_fails_naming_the_invalid_AI_variable(string variable, string value)
    {
        var ex = await StartAsync(new Dictionary<string, string?> { [variable] = value });

        ex.Message.ShouldContain(variable);
    }

    [Fact]
    public async Task An_unencrypted_provider_address_needs_insecure_http_to_be_allowed()
    {
        var ex = await StartAsync(new Dictionary<string, string?>
        {
            ["QUERYAI_ALLOW_INSECURE_HTTP"] = "false",
            ["QUERYAI_OPENROUTER_BASE_URL"] = "http://provedor.test",
        });

        ex.Message.ShouldContain("QUERYAI_OPENROUTER_BASE_URL");
    }

    [Theory]
    [InlineData("")]
    [InlineData("change-me")]
    public async Task The_instance_starts_without_an_AI_key(string key)
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var factory = new QueryAIWebApplicationFactory(
            connectionString, new Dictionary<string, string?> { ["QUERYAI_OPENROUTER_API_KEY"] = key });

        Should.NotThrow(() => _ = factory.Server);
    }

    private async Task<OptionsValidationException> StartAsync(Dictionary<string, string?> settings)
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var factory = new QueryAIWebApplicationFactory(connectionString, settings);
        return Should.Throw<OptionsValidationException>(() => _ = factory.Server);
    }
}
