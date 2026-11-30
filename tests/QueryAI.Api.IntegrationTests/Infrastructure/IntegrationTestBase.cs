using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;

namespace QueryAI.Api.IntegrationTests.Infrastructure;

public abstract class IntegrationTestBase(PostgresFixture postgres) : IAsyncLifetime
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    protected PostgresFixture Postgres { get; } = postgres;

    protected QueryAIWebApplicationFactory Factory { get; private set; } = null!;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected virtual IReadOnlyDictionary<string, string?>? Settings => null;

    protected virtual void ConfigureServices(IServiceCollection services)
    {
    }

    public virtual async ValueTask InitializeAsync()
    {
        Factory = new QueryAIWebApplicationFactory(await Postgres.CreateDatabaseAsync(), Settings, ConfigureServices);
        _ = Factory.Server;
    }

    public virtual async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password }, Json);

    protected static Task<HttpResponseMessage> CreateAccountAsync(
        HttpClient client,
        string name = QueryAIWebApplicationFactory.AccountName,
        string email = QueryAIWebApplicationFactory.AccountEmail,
        string password = QueryAIWebApplicationFactory.AccountPassword,
        string? passwordConfirmation = null) =>
        client.PostAsJsonAsync(
            "/api/setup/account",
            new { name, email, password, passwordConfirmation = passwordConfirmation ?? password },
            Json,
            Ct);

    protected async Task<HttpClient> CreateAccountClientAsync()
    {
        var client = Factory.CreateApiClient();
        (await CreateAccountAsync(client)).StatusCode.ShouldBe(HttpStatusCode.Created);
        return client;
    }

    protected async Task EnsureAccountAsync() => await CreateAccountClientAsync();

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Json, Ct);

    protected static async Task<string?> ReadProblemCodeAsync(HttpResponseMessage response)
    {
        var json = await ReadJsonAsync(response);
        return json.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}
