using System.Diagnostics;
using System.Net.Http.Json;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Api.IntegrationTests.Operations;

namespace QueryAI.Api.IntegrationTests.Querying;

public sealed class QueryCancellationTests(PostgresFixture postgres) : QueryTestBase(postgres)
{
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await SeedShopAsync();
    }

    private Task<long> ActiveStatementsAsync(string containing = "") =>
        MigrationTests.CountAsync(
            Postgres.ServerConnectionString,
            $"pg_stat_activity WHERE datname = '{External.Access.Database}' AND application_name = 'queryai-query' AND state = 'active' AND query LIKE '%{containing}%'");

    private static async Task<TimeSpan> WaitUntilAsync(Func<Task<bool>> condition, TimeSpan limit)
    {
        var watch = Stopwatch.StartNew();
        while (!await condition())
        {
            watch.Elapsed.ShouldBeLessThan(limit);
            await Task.Delay(50, Ct);
        }

        return watch.Elapsed;
    }

    [Fact]
    public async Task Cancelling_the_request_stops_the_statement_within_2_seconds()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var request = Client.PostAsJsonAsync(
            QueriesUrl,
            new { statement = "SELECT count(*) FROM loja.numeros a CROSS JOIN loja.numeros b CROSS JOIN loja.numeros c" },
            Json,
            cancellation.Token);
        await WaitUntilAsync(
            async () => await ActiveStatementsAsync("loja.numeros") >= 1, TimeSpan.FromSeconds(10));
        await Task.Delay(TimeSpan.FromMilliseconds(500), Ct);
        (await ActiveStatementsAsync("loja.numeros")).ShouldBeGreaterThanOrEqualTo(1);

        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => request);
        var stopped = await WaitUntilAsync(async () => await ActiveStatementsAsync() == 0, TimeSpan.FromSeconds(5));
        stopped.ShouldBeLessThan(TimeSpan.FromSeconds(2));
        await WaitUntilAsync(
            async () => await MigrationTests.CountAsync(
                Factory.ConnectionString, "query_records WHERE status = 'Cancelled' AND duration_ms IS NOT NULL") == 1,
            TimeSpan.FromSeconds(5));
    }
}
