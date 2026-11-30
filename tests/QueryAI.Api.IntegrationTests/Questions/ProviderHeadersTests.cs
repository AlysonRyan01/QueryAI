using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using QueryAI.Api.IntegrationTests.Infrastructure;

namespace QueryAI.Api.IntegrationTests.Questions;

public sealed class ProviderHeadersTests(PostgresFixture postgres) : IntegrationTestBase(postgres)
{
    private static async Task<string> ReadRequestHeadersAsync(TcpListener listener)
    {
        using var connection = await listener.AcceptTcpClientAsync(Ct);
        var stream = connection.GetStream();
        var received = new StringBuilder();
        var buffer = new byte[4096];
        while (!received.ToString().Contains("\r\n\r\n", StringComparison.Ordinal))
        {
            var read = await stream.ReadAsync(buffer, Ct);
            read.ShouldBeGreaterThan(0);
            received.Append(Encoding.ASCII.GetString(buffer, 0, read));
        }

        await stream.WriteAsync(
            "HTTP/1.1 302 Found\r\nLocation: http://127.0.0.1:1/\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(), Ct);
        return received.ToString();
    }

    [Fact]
    public async Task The_real_transport_adds_no_tracing_headers_and_follows_no_redirect()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var activity = new Activity("request").SetIdFormat(ActivityIdFormat.W3C).Start();
        activity.AddBaggage("usuario", "identificador");
        using var client = Factory.Services.GetRequiredService<IHttpClientFactory>().CreateClient("openrouter");

        var received = ReadRequestHeadersAsync(listener);
        using var response = await client.GetAsync(new Uri($"http://127.0.0.1:{port}/models"), Ct);
        var headers = await received;

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        headers.ShouldNotContain("traceparent", Case.Insensitive);
        headers.ShouldNotContain("baggage", Case.Insensitive);
        headers.ShouldNotContain("Correlation-Context", Case.Insensitive);
        headers.ShouldNotContain("identificador");
    }
}
