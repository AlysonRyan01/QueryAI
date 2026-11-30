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

    private async Task<OptionsValidationException> StartAsync(Dictionary<string, string?> settings)
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var factory = new QueryAIWebApplicationFactory(connectionString, settings);
        return Should.Throw<OptionsValidationException>(() => _ = factory.Server);
    }
}
