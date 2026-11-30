using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(QueryAI.Api.IntegrationTests.Infrastructure.SqlServerFixture))]

namespace QueryAI.Api.IntegrationTests.Infrastructure;

public sealed class SqlServerFixture : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private MsSqlContainer? _container;
    private string? _connectionString;

    public async Task<string> GetServerConnectionStringAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_connectionString is not null)
            {
                return _connectionString;
            }

            var external = Environment.GetEnvironmentVariable("QUERYAI_TEST_SQLSERVER");
            if (!string.IsNullOrWhiteSpace(external))
            {
                _connectionString = external;
                return _connectionString;
            }

            _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
            await _container.StartAsync();
            _connectionString = _container.GetConnectionString();
            return _connectionString;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }

        _gate.Dispose();
    }
}
