using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;

namespace QueryAI.Api.IntegrationTests.Connections;

public sealed class UnsupportedDatabaseKindTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    private HttpClient _client = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _client = await CreateAccountClientAsync();
    }

    private static object Body(string kind) => new
    {
        Name = "Externa",
        Kind = kind,
        Host = "db.local",
        Port = 5432,
        Database = "vendas",
        Username = "leitor",
        Password = "senha-do-banco",
        UseEncryption = false,
    };

    private static async Task ShouldBeRefusedAsync(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadProblemCodeAsync(response)).ShouldBe("validation_failed");
    }

    private async Task<int> CountConnectionsAsync() =>
        (await ReadJsonAsync(await _client.GetAsync("/api/connections", Ct))).GetArrayLength();

    [Theory]
    [InlineData("/api/connections")]
    [InlineData("/api/connections/test")]
    public async Task Sql_server_is_refused_and_nothing_is_saved(string url)
    {
        await ShouldBeRefusedAsync(await _client.PostAsJsonAsync(url, Body("SqlServer"), Json, Ct));

        (await CountConnectionsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Changing_a_connection_to_sql_server_is_refused()
    {
        var created = await _client.PostAsJsonAsync("/api/connections", Body("PostgreSql"), Json, Ct);
        var id = (await ReadJsonAsync(created)).GetProperty("id").GetGuid();

        await ShouldBeRefusedAsync(
            await _client.PutAsJsonAsync($"/api/connections/{id}", Body("SqlServer"), Json, Ct));

        var saved = await ReadJsonAsync(await _client.GetAsync($"/api/connections/{id}", Ct));
        saved.GetProperty("kind").GetString().ShouldBe("PostgreSql");
    }
}
