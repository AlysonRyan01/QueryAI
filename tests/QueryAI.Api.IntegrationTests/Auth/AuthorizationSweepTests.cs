using System.Net;
using QueryAI.Api.IntegrationTests.Infrastructure;

namespace QueryAI.Api.IntegrationTests.Auth;

public sealed class AuthorizationSweepTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    private static readonly string[] PublicEndpoints =
    [
        "GET /health/live", "GET /health/ready", "GET /api/version", "POST /api/auth/login",
        "GET /api/setup/status", "POST /api/setup/account",
    ];

    [Fact]
    public async Task All_non_public_endpoints_return_401_anonymously()
    {
        var endpoints = EndpointEnumerator.List(Factory.Services)
            .Where(e => !PublicEndpoints.Contains($"{e.Method} {e.Template}"))
            .Where(e => !e.Template.StartsWith("/openapi", StringComparison.Ordinal) && !e.Template.StartsWith("/scalar", StringComparison.Ordinal))
            .ToList();
        endpoints.ShouldNotBeEmpty();

        var client = Factory.CreateApiClient();
        var failures = new List<string>();
        foreach (var endpoint in endpoints)
        {
            using var request = endpoint.CreateRequest();
            var response = await client.SendAsync(request, Ct);
            if (response.StatusCode != HttpStatusCode.Unauthorized)
            {
                failures.Add($"{endpoint.Method} {endpoint.Template} -> {(int)response.StatusCode}");
            }
        }

        failures.ShouldBeEmpty();
    }

    [Fact]
    public void The_sweep_covers_every_connection_endpoint()
    {
        var connectionEndpoints = EndpointEnumerator.List(Factory.Services)
            .Select(e => $"{e.Method} {e.Template}")
            .Where(e => e.Contains("/api/connections", StringComparison.Ordinal))
            .ToList();

        connectionEndpoints.Count.ShouldBe(13);
        connectionEndpoints.ShouldAllBe(e => !PublicEndpoints.Contains(e));
    }

    [Fact]
    public void The_sweep_covers_every_AI_endpoint()
    {
        var aiEndpoints = EndpointEnumerator.List(Factory.Services)
            .Select(e => $"{e.Method} {e.Template}")
            .Where(e => e.Contains("/api/ai", StringComparison.Ordinal))
            .ToList();

        aiEndpoints.Count.ShouldBe(6);
        aiEndpoints.ShouldAllBe(e => !PublicEndpoints.Contains(e));
    }

    [Theory]
    [InlineData("/api/conversations", 5)]
    [InlineData("/api/chat/", 2)]
    public void The_sweep_covers_every_chat_endpoint(string prefix, int expected)
    {
        var endpoints = EndpointEnumerator.List(Factory.Services)
            .Select(e => $"{e.Method} {e.Template}")
            .Where(e => e.Contains(prefix, StringComparison.Ordinal))
            .ToList();

        endpoints.Count.ShouldBe(expected);
        endpoints.ShouldAllBe(e => !PublicEndpoints.Contains(e));
    }

    [Fact]
    public async Task Every_public_endpoint_is_mapped()
    {
        var mapped = EndpointEnumerator.List(Factory.Services).Select(e => $"{e.Method} {e.Template}").ToHashSet(StringComparer.Ordinal);

        PublicEndpoints.Where(p => !mapped.Contains(p)).ShouldBeEmpty();
    }
}
