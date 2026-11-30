using System.Diagnostics;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Domain.Structures.Enums;

namespace QueryAI.Api.IntegrationTests.Structures;

public sealed class LargeStructureTests(PostgresFixture postgres) : StructureTestBase(postgres)
{
    [Fact]
    public async Task A_thousand_tables_are_browsable_within_10_seconds()
    {
        await External.ExecuteAsync("CREATE SCHEMA carga");
        for (var batch = 0; batch < 10; batch++)
        {
            await External.ExecuteAsync(string.Join(';', Enumerable.Range(batch * 100, 100).Select(i =>
                $"CREATE TABLE carga.tabela_{i:D4} (id integer, nome text, criado_em timestamp, valor numeric(10,2), ativo boolean)")));
        }

        await External.ExecuteAsync(
            $"GRANT USAGE ON SCHEMA carga TO \"{External.Access.Username}\"; GRANT SELECT ON ALL TABLES IN SCHEMA carga TO \"{External.Access.Username}\"");
        var watch = Stopwatch.StartNew();

        var refresh = await RefreshAsync();
        var structure = await ReadStructureAsync();

        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(10));
        refresh.GetProperty("status").GetString().ShouldBe(nameof(StructureReadStatus.Succeeded));
        structure.GetProperty("objects").GetArrayLength().ShouldBe(1000);
        var ids = structure.GetProperty("objects").EnumerateArray().Select(o => o.GetProperty("id").GetGuid()).ToList();

        await RefreshAsync();

        (await ReadStructureAsync()).GetProperty("objects").EnumerateArray()
            .Select(o => o.GetProperty("id").GetGuid())
            .ShouldBe(ids);
    }
}
