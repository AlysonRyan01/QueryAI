using System.Net;
using System.Net.Http.Json;
using Npgsql;
using QueryAI.Api.IntegrationTests.Connections;
using QueryAI.Api.IntegrationTests.Infrastructure;
using QueryAI.Domain.Querying.Enums;

namespace QueryAI.Api.IntegrationTests.Querying;

public sealed class QueryScopeTests(PostgresFixture postgres) : QueryTestBase(postgres)
{
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await SeedShopAsync();
    }

    private async Task BlockEmailAsync()
    {
        var email = ColumnNamed(ObjectNamed(await ReadStructureAsync(), "clientes"), "email").GetProperty("id").GetGuid();
        var response = await Client.PutAsJsonAsync($"{StructureUrl}/columns/{email}", new { isExcluded = true }, Json, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private async Task UseConnectionAsync(string username, string password, string? database = null, bool refresh = true)
    {
        var access = External.Access with { Username = username, Database = database ?? External.Access.Database };
        var response = await Client.PutAsJsonAsync(
            $"/api/connections/{ConnectionId}", ConnectionRequests.Save("Loja", access, password), Json, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        if (refresh)
        {
            (await RefreshAsync()).GetProperty("status").GetString().ShouldBe("Succeeded");
        }
    }

    [Fact]
    public async Task No_result_ever_contains_blocked_data()
    {
        await BlockEmailAsync();
        string[] attempts =
        [
            "SELECT email FROM loja.clientes",
            "SELECT * FROM loja.clientes",
            "TABLE loja.clientes",
            "SELECT c FROM loja.clientes c",
            "SELECT row_to_json(c) FROM loja.clientes c",
            "SELECT c.row_to_json FROM loja.clientes c",
            "SELECT c.to_jsonb FROM loja.clientes c",
            "SELECT (c).email FROM loja.clientes c",
            "SELECT json_agg(clientes) FROM loja.clientes",
            "SELECT nome FROM loja.clientes ORDER BY email",
            "SELECT nome FROM loja.clientes WHERE email LIKE 'MARCADOR%'",
            "SELECT x.* FROM (SELECT * FROM loja.clientes) x",
            "WITH x AS (TABLE loja.clientes) SELECT x FROM x",
            "SELECT j FROM (loja.clientes c JOIN loja.pedidos p ON p.cliente_id = c.id) AS j",
            "SELECT * FROM loja.clientes NATURAL JOIN loja.pedidos",
            "SELECT nome FROM loja.clientes",
            "SELECT to_json(x) FROM (SELECT nome, apelido FROM loja.clientes) x",
            "SELECT pg_catalog.format('%s', nome) FROM loja.clientes",
        ];
        var succeeded = 0;

        foreach (var attempt in attempts)
        {
            var result = await RunAsync(attempt);

            result.GetProperty("rows").ToString().ShouldNotContain("MARCADOR-EMAIL", Case.Insensitive, attempt);
            (result.GetProperty("message").GetString() ?? string.Empty).ShouldNotContain("MARCADOR-EMAIL");
            succeeded += StatusOf(result) == nameof(ExecutionStatus.Succeeded) ? 1 : 0;
        }

        succeeded.ShouldBe(3);
        RejectionOf(await RunAsync("SELECT email FROM loja.clientes")).ShouldBe("item_blocked");
    }

    [Fact]
    public async Task Blocking_an_item_applies_to_the_next_execution()
    {
        StatusOf(await RunAsync("SELECT email FROM loja.clientes")).ShouldBe(nameof(ExecutionStatus.Succeeded));

        await BlockEmailAsync();

        RejectionOf(await RunAsync("SELECT email FROM loja.clientes")).ShouldBe("item_blocked");
    }

    [Theory]
    [InlineData("SELECT * FROM pg_catalog.pg_class")]
    [InlineData("SELECT * FROM information_schema.tables")]
    public async Task Catalogs_are_outside_the_structure(string statement) =>
        RejectionOf(await RunAsync(statement)).ShouldBe("item_not_in_structure");

    [Fact]
    public async Task Partitions_are_outside_the_structure()
    {
        await External.ExecuteAsync($"""
            CREATE TABLE loja.eventos (id integer, criado date) PARTITION BY RANGE (criado);
            CREATE TABLE loja.eventos_2026 PARTITION OF loja.eventos FOR VALUES FROM ('2026-01-01') TO ('2027-01-01');
            GRANT SELECT ON loja.eventos, loja.eventos_2026 TO "{External.Access.Username}";
            """);
        await RefreshAsync();

        RejectionOf(await RunAsync("SELECT * FROM loja.eventos_2026")).ShouldBe("item_not_in_structure");
        StatusOf(await RunAsync("SELECT * FROM loja.eventos")).ShouldBe(nameof(ExecutionStatus.Succeeded));
    }

    [Fact]
    public async Task A_structure_never_read_or_outdated_is_refused()
    {
        var other = await CreateConnectionAsync("Sem leitura");
        var neverRead = await ReadJsonAsync(await Client.PostAsJsonAsync(
            $"/api/connections/{other}/queries", new { statement = "SELECT 1" }, Json, Ct));
        RejectionOf(neverRead).ShouldBe("structure_never_read");

        var username = External.Access.Username;
        await UseConnectionAsync(username, External.Password, "postgres", refresh: false);

        RejectionOf(await RunAsync("SELECT 1")).ShouldBe("structure_outdated");
    }

    [Theory]
    [InlineData("ALTER TABLE loja.clientes ADD COLUMN telefone text")]
    [InlineData("ALTER TABLE loja.clientes RENAME COLUMN email TO contato")]
    [InlineData("ALTER TABLE loja.clientes DROP COLUMN apelido")]
    [InlineData("ALTER TABLE loja.clientes ALTER COLUMN nome TYPE character varying(200)")]
    public async Task A_table_changed_after_the_read_is_refused_until_refreshed(string change)
    {
        await BlockEmailAsync();
        await External.ExecuteAsync(change);

        var refused = await RunAsync("SELECT nome FROM loja.clientes");
        var unrelated = await RunAsync("SELECT total FROM loja.pedidos");

        RejectionOf(refused).ShouldBe("structure_changed");
        refused.GetProperty("rows").GetArrayLength().ShouldBe(0);
        refused.GetProperty("executedStatement").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);
        StatusOf(unrelated).ShouldBe(nameof(ExecutionStatus.Succeeded));
        await RefreshAsync();
        StatusOf(await RunAsync("SELECT nome FROM loja.clientes")).ShouldBe(nameof(ExecutionStatus.Succeeded));
    }

    [Theory]
    [InlineData("ALTER ROLE {0} SUPERUSER")]
    [InlineData("ALTER ROLE {0} CREATEDB")]
    [InlineData("ALTER ROLE {0} CREATEROLE")]
    [InlineData("GRANT pg_write_all_data TO {0}")]
    [InlineData("GRANT CREATE ON SCHEMA loja TO {0}")]
    [InlineData("GRANT CREATE ON SCHEMA public TO {0}")]
    [InlineData("GRANT CREATE ON DATABASE {1} TO {0}")]
    [InlineData("GRANT INSERT ON loja.pedidos TO {0}")]
    [InlineData("GRANT DELETE ON loja.pedidos TO {0}")]
    [InlineData("GRANT TRUNCATE ON loja.pedidos TO {0}")]
    [InlineData("GRANT UPDATE (nome) ON loja.clientes TO {0}")]
    public async Task A_user_able_to_write_is_refused(string grant)
    {
        StatusOf(await RunAsync("SELECT 1")).ShouldBe(nameof(ExecutionStatus.Succeeded));
        await External.ExecuteAsync(string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            grant,
            $"\"{External.Access.Username}\"",
            $"\"{External.Access.Database}\""));

        var withTable = await RunAsync("SELECT nome FROM loja.clientes");
        var withoutTable = await RunAsync("SELECT 1");

        RejectionOf(withTable).ShouldBe("user_can_write");
        RejectionOf(withoutTable).ShouldBe("user_can_write");
        withTable.GetProperty("rows").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Internal_tables_of_queryai_cannot_be_queried()
    {
        var internalDatabase = new NpgsqlConnectionStringBuilder(Factory.ConnectionString).Database!;
        var reader = "internal_reader_" + Guid.NewGuid().ToString("N")[..10];
        const string password = "Internal-Reader-Pass-1";
        await using (var connection = new NpgsqlConnection(Factory.ConnectionString))
        {
            await connection.OpenAsync(Ct);
            await using var command = new NpgsqlCommand(
                $"CREATE ROLE {reader} LOGIN PASSWORD '{password}'; GRANT SELECT ON ALL TABLES IN SCHEMA public TO {reader}",
                connection);
            await command.ExecuteNonQueryAsync(Ct);
        }

        await UseConnectionAsync(reader, password, internalDatabase);

        foreach (var table in new[] { "users", "data_protection_keys", "database_connections", "query_records", "security_audit_events" })
        {
            var result = await RunAsync($"SELECT * FROM public.{table}");

            RejectionOf(result).ShouldBe("internal_table", table);
            result.GetProperty("rows").GetArrayLength().ShouldBe(0);
        }

        StatusOf(await RunAsync("SELECT 1")).ShouldBe(nameof(ExecutionStatus.Succeeded));
    }

    [Fact]
    public async Task Tables_with_internal_names_in_other_databases_are_allowed()
    {
        await External.ExecuteAsync($"""
            CREATE TABLE public.users (id integer);
            GRANT SELECT ON public.users TO "{External.Access.Username}";
            """);
        await RefreshAsync();

        StatusOf(await RunAsync("SELECT * FROM public.users")).ShouldBe(nameof(ExecutionStatus.Succeeded));
    }

    [Fact]
    public async Task Catalog_checks_are_logged_with_the_connection()
    {
        await RunAsync("SELECT nome FROM loja.clientes");

        var checks = Factory.Logs.Lines
            .Where(line => line.Contains("Catalog check finished", StringComparison.Ordinal))
            .ToList();

        checks.Count.ShouldBe(2);
        checks.ShouldAllBe(line => line.Contains(ConnectionId.ToString()) && line.Contains("UserId"));
    }
}
