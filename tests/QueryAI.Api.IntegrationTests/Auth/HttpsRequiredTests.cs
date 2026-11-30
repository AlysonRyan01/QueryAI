using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;

namespace QueryAI.Api.IntegrationTests.Auth;

public sealed class HttpsRequiredTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    protected override IReadOnlyDictionary<string, string?> Settings =>
        new Dictionary<string, string?> { ["QUERYAI_ALLOW_INSECURE_HTTP"] = "false" };

    [Fact]
    public async Task Login_over_plain_http_returns_https_required()
    {
        var response = await LoginAsync(Factory.CreateApiClient(), QueryAIWebApplicationFactory.AccountEmail, QueryAIWebApplicationFactory.AccountPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadProblemCodeAsync(response)).ShouldBe("https_required");
    }

    [Fact]
    public async Task Account_creation_over_plain_http_returns_https_required()
    {
        var response = await CreateAccountAsync(Factory.CreateApiClient());

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadProblemCodeAsync(response)).ShouldBe("https_required");
        (await ReadJsonAsync(await Factory.CreateApiClient().GetAsync("/api/setup/status", Ct)))
            .GetProperty("accountExists").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Requests_forwarded_as_https_by_trusted_proxy_succeed_with_secure_cookie()
    {
        var client = Factory.CreateApiClient();

        var created = await SendForwardedAsync(client, "/api/setup/account", new
        {
            name = QueryAIWebApplicationFactory.AccountName,
            email = QueryAIWebApplicationFactory.AccountEmail,
            password = QueryAIWebApplicationFactory.AccountPassword,
            passwordConfirmation = QueryAIWebApplicationFactory.AccountPassword,
        });
        created.StatusCode.ShouldBe(HttpStatusCode.Created);

        var response = await SendForwardedAsync(client, "/api/auth/login", new
        {
            email = QueryAIWebApplicationFactory.AccountEmail,
            password = QueryAIWebApplicationFactory.AccountPassword,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("queryai.session=", StringComparison.Ordinal))
            .ShouldContain("secure", Case.Insensitive);
    }

    private static async Task<HttpResponseMessage> SendForwardedAsync(HttpClient client, string path, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-Forwarded-Proto", "https");
        return await client.SendAsync(request, Ct);
    }
}
