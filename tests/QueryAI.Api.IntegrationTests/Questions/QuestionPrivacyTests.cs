using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;

namespace QueryAI.Api.IntegrationTests.Questions;

public sealed class QuestionPrivacyTests(PostgresFixture postgres) : QuestionTestBase(postgres)
{
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await SeedShopAsync();
        await External.ExecuteAsync($"""
            CREATE TABLE loja.tabela_bloqueada (coluna_interna text);
            GRANT SELECT ON loja.tabela_bloqueada TO "{External.Access.Username}";
            """);
        await RefreshAsync();
        var structure = await ReadStructureAsync();
        var email = ColumnNamed(ObjectNamed(structure, "clientes"), "email").GetProperty("id").GetGuid();
        var blocked = ObjectNamed(structure, "tabela_bloqueada").GetProperty("id").GetGuid();
        (await Client.PutAsJsonAsync($"{StructureUrl}/columns/{email}", new { isExcluded = true }, Json, Ct))
            .EnsureSuccessStatusCode();
        (await Client.PutAsJsonAsync($"{StructureUrl}/objects/{blocked}", new { isExcluded = true }, Json, Ct))
            .EnsureSuccessStatusCode();
        await AddModelRowAsync();
    }

    [Fact]
    public async Task Nothing_but_released_names_and_types_reaches_the_provider()
    {
        Provider.Tables = ["loja.clientes", "loja.tabela_bloqueada", "loja.pedidos"];
        Provider.Answer = FakeOpenRouterHandler.SqlAnswer("SELECT c.nome::integer FROM loja.clientes c");
        var answer = await AskAsync();
        await Client.PostAsJsonAsync(
            QueriesUrl,
            new { statement = answer.GetProperty("sql").GetString(), questionId = answer.GetProperty("recordId").GetGuid() },
            Json,
            Ct);
        await AskAsync();

        var sent = string.Join('\n', Provider.ChatRequests.Select(r => r.Body));

        sent.ShouldContain("loja.clientes");
        sent.ShouldContain("apelido");
        string[] forbidden =
        [
            "MARCADOR-EMAIL", "email", "coluna_interna", "Ana", "Bruno", External.Password,
            External.Access.Username, External.Access.Database, Key, "invalid input syntax",
            QueryAIWebApplicationFactory.AccountEmail, QueryAIWebApplicationFactory.AccountName,
            ConnectionId.ToString(),
        ];
        foreach (var secret in forbidden)
        {
            sent.ShouldNotContain(secret, Case.Sensitive, secret);
        }

        Provider.ChatRequests[0].Body.ShouldNotContain("tabela_bloqueada");
        Provider.Requests.ShouldAllBe(r => !r.Headers.Contains("Referer") && !r.Headers.Contains("Title"));
    }

    [Fact]
    public async Task The_key_never_appears_in_answers_records_or_logs()
    {
        var answer = await AskAsync();
        Provider.FailWith = System.Net.HttpStatusCode.Unauthorized;
        var failed = await AskAsync();

        CodeOf(failed).ShouldBe("key_rejected");
        answer.ToString().ShouldNotContain(Key);
        failed.ToString().ShouldNotContain(Key);
        Factory.Logs.AllText.ShouldNotContain(Key);
        Factory.Logs.AllText.ShouldNotContain("quais clientes existem?");
        (await MigrationTests.CountAsync(
            Factory.ConnectionString, $"question_records r WHERE r::text LIKE '%{Key}%'")).ShouldBe(0);
    }
}
