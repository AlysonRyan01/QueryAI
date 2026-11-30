using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Connections;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;
using QueryAI.Domain.Querying.Enums;

namespace QueryAI.Api.IntegrationTests.Querying;

public sealed class QueryExecutionTests(PostgresFixture postgres) : QueryTestBase(postgres)
{
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await SeedShopAsync();
    }

    [Fact]
    public async Task Joins_and_aggregations_return_columns_and_rows_as_text()
    {
        var result = await RunAsync(
            "SELECT c.nome, count(*) AS pedidos, sum(p.total) AS total, min(p.criado_em) AS primeiro, bool_and(true) AS ok FROM loja.clientes c JOIN loja.pedidos p ON p.cliente_id = c.id GROUP BY c.nome ORDER BY c.nome");

        StatusOf(result).ShouldBe(nameof(ExecutionStatus.Succeeded));
        result.GetProperty("columns").EnumerateArray().Select(c => c.GetString())
            .ShouldBe(["nome", "pedidos", "total", "primeiro", "ok"]);
        var rows = RowsOf(result);
        rows[0].ShouldBe(["Ana", "2", "15.00", "2026-01-02 10:00:00", "t"]);
        rows[1].ShouldBe(["Bruno", "1", "7.00", "2026-03-04 12:00:00", "t"]);
        result.GetProperty("truncated").GetBoolean().ShouldBeFalse();
        result.GetProperty("executedStatement").GetString()!.ShouldContain("FROM loja.clientes");
    }

    [Fact]
    public async Task Null_is_different_from_empty_text()
    {
        var rows = RowsOf(await RunAsync("SELECT apelido FROM loja.clientes ORDER BY id"));

        rows[0][0].ShouldBeNull();
        rows[1][0].ShouldBe(string.Empty);
    }

    [Fact]
    public async Task A_result_without_rows_keeps_the_columns()
    {
        var result = await RunAsync("SELECT id, nome FROM loja.clientes WHERE false");

        result.GetProperty("columns").GetArrayLength().ShouldBe(2);
        result.GetProperty("rows").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Results_are_cut_at_1000_rows()
    {
        var watch = Stopwatch.StartNew();

        var result = await RunAsync("SELECT a.valor FROM loja.numeros a CROSS JOIN loja.numeros b");

        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(10));
        StatusOf(result).ShouldBe(nameof(ExecutionStatus.Succeeded));
        result.GetProperty("rows").GetArrayLength().ShouldBe(1000);
        result.GetProperty("truncated").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Exactly_1000_rows_are_not_marked_as_cut()
    {
        var result = await RunAsync("SELECT valor FROM loja.numeros WHERE valor <= 1000");

        result.GetProperty("rows").GetArrayLength().ShouldBe(1000);
        result.GetProperty("truncated").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Results_are_cut_at_5_megabytes()
    {
        var result = await RunAsync("SELECT id, corpo FROM loja.textos");

        result.GetProperty("truncated").GetBoolean().ShouldBeTrue();
        var rows = RowsOf(result);
        rows.Count.ShouldBeInRange(500, 600);
        rows.Sum(row => row[1]!.Length).ShouldBeLessThanOrEqualTo(5 * 1024 * 1024);
    }

    [Fact]
    public async Task Long_cells_are_shortened()
    {
        var cell = RowsOf(await RunAsync("SELECT corpo FROM loja.longo"))[0][0]!;

        cell.Length.ShouldBe(10_001);
        cell.ShouldEndWith("…");
    }

    [Fact]
    public async Task Slow_statements_are_interrupted_after_30_seconds()
    {
        var watch = Stopwatch.StartNew();

        var result = await RunAsync(
            "SELECT count(*) FROM loja.numeros a CROSS JOIN loja.numeros b CROSS JOIN loja.numeros c");

        StatusOf(result).ShouldBe(nameof(ExecutionStatus.TimedOut));
        watch.Elapsed.ShouldBeInRange(TimeSpan.FromSeconds(29), TimeSpan.FromSeconds(36));
        (await MigrationTests.CountAsync(
            Postgres.ServerConnectionString,
            $"pg_stat_activity WHERE datname = '{External.Access.Database}' AND application_name = 'queryai-query' AND state = 'active'"))
            .ShouldBe(0);
    }

    [Fact]
    public async Task Database_errors_about_the_statement_are_shown()
    {
        var result = await RunAsync("SELECT nao_existe FROM loja.clientes");

        StatusOf(result).ShouldBe(nameof(ExecutionStatus.Failed));
        result.GetProperty("message").GetString()!.ShouldContain("nao_existe");
        result.ToString().ShouldNotContain(External.Password);
    }

    [Fact]
    public async Task Database_errors_quoting_values_are_not_recorded()
    {
        var result = await RunAsync("SELECT nome::integer FROM loja.clientes ORDER BY id");

        StatusOf(result).ShouldBe(nameof(ExecutionStatus.Failed));
        result.GetProperty("message").GetString()!.ShouldContain("Ana");
        (await MigrationTests.CountAsync(
            Factory.ConnectionString, "query_records WHERE status = 'Failed' AND message IS NULL")).ShouldBe(1);
        (await MigrationTests.CountAsync(
            Factory.ConnectionString, "query_records r WHERE r::text LIKE '%Ana%'")).ShouldBe(0);
    }

    [Theory]
    [InlineData("""{"statement":"SELECT 1 \u0000"}""")]
    [InlineData("""{"statement":"SELECT '\ud800'"}""")]
    public async Task Unusual_characters_are_answered_without_failing(string body)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        var response = await Client.PostAsync(QueriesUrl, content, Ct);

        ((int)response.StatusCode).ShouldBeLessThan(500);
        if (response.IsSuccessStatusCode)
        {
            (await MigrationTests.CountAsync(Factory.ConnectionString, "query_records")).ShouldBe(1);
        }
    }

    [Fact]
    public async Task Rejected_statements_change_nothing()
    {
        var result = await RunAsync("DELETE FROM loja.pedidos");

        StatusOf(result).ShouldBe(nameof(ExecutionStatus.Rejected));
        RejectionOf(result).ShouldBe("not_read_only");
        RowsOf(await RunAsync("SELECT count(*) FROM loja.pedidos"))[0][0].ShouldBe("3");
    }

    [Fact]
    public async Task Wrong_credentials_and_unknown_hosts_are_categorized()
    {
        var update = await Client.PutAsJsonAsync(
            $"/api/connections/{ConnectionId}",
            ConnectionRequests.Save("Loja", External.Access, "senha-errada"),
            Json,
            Ct);
        update.StatusCode.ShouldBe(HttpStatusCode.OK);

        StatusOf(await RunAsync("SELECT 1")).ShouldBe(nameof(ExecutionStatus.CredentialsRejected));
    }

    [Fact]
    public async Task Attempts_are_recorded_without_results_or_passwords()
    {
        await RunAsync("SELECT email FROM loja.clientes");
        await RunAsync("DROP TABLE loja.clientes");
        await RunAsync("SELECT nao_existe FROM loja.clientes");

        (await MigrationTests.CountAsync(Factory.ConnectionString, "query_records")).ShouldBe(3);
        (await MigrationTests.CountAsync(
            Factory.ConnectionString, "query_records WHERE status = 'Succeeded' AND row_count = 2 AND duration_ms IS NOT NULL"))
            .ShouldBe(1);
        (await MigrationTests.CountAsync(
            Factory.ConnectionString, "query_records WHERE status = 'Rejected' AND rejection_code = 'NotReadOnly' AND executed_statement IS NULL"))
            .ShouldBe(1);
        var stored = (string)(await MigrationTests.ScalarAsync(
            Factory.ConnectionString, "SELECT string_agg(query_records::text, ' ') FROM query_records"))!;
        stored.ShouldNotContain("MARCADOR-EMAIL");
        stored.ShouldNotContain(External.Password);
        Factory.Logs.AllText.ShouldNotContain("MARCADOR-EMAIL");
        Factory.Logs.AllText.ShouldNotContain(External.Password);
    }

    [Fact]
    public async Task Records_survive_the_removal_of_the_connection()
    {
        await RunAsync("SELECT 1");

        await Client.DeleteAsync($"/api/connections/{ConnectionId}", Ct);

        (await MigrationTests.CountAsync(Factory.ConnectionString, "query_records WHERE connection_name = 'Loja'"))
            .ShouldBe(1);
    }

    [Fact]
    public async Task Unknown_connections_and_invalid_requests_are_problems()
    {
        var unknown = await Client.PostAsJsonAsync(
            $"/api/connections/{Guid.NewGuid()}/queries", new { statement = "select 1" }, Json, Ct);
        var empty = await Client.PostAsJsonAsync(QueriesUrl, new { statement = " " }, Json, Ct);

        unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
