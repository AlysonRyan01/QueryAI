using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;

namespace QueryAI.Api.IntegrationTests.Infrastructure;

public sealed class QueryAIWebApplicationFactory(
    string connectionString,
    IReadOnlyDictionary<string, string?>? settings = null,
    Action<IServiceCollection>? configureServices = null) : WebApplicationFactory<Program>
{
    public const string AccountName = "Conta Teste";
    public const string AccountEmail = "conta@queryai.test";
    public const string AccountPassword = "Account-Initial-Pass-1";
    public const string EncryptionKey = "cXVlcnlhaS10ZXN0LWVuY3J5cHRpb24ta2V5LTAwMDE=";

    public string ConnectionString => connectionString;

    public CapturingSink Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var defaults = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = connectionString,
            ["QUERYAI_ALLOW_INSECURE_HTTP"] = "true",
            ["QUERYAI_LOGIN_RATE_LIMIT_PER_MINUTE"] = "1000",
            ["QUERYAI_LOG_LEVEL"] = "Debug",
            ["QUERYAI_ENCRYPTION_KEY"] = EncryptionKey,
        };
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            defaults[key] = value;
        }

        foreach (var (key, value) in defaults)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ILogEventSink>(Logs);
            services.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, LoopbackRemoteIpStartupFilter>();
            configureServices?.Invoke(services);
        });
    }

    public HttpClient CreateApiClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true, AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Requested-With", "QueryAI");
        return client;
    }
}
