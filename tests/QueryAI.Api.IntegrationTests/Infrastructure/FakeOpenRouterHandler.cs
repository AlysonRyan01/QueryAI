using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;

namespace QueryAI.Api.IntegrationTests.Infrastructure;

public sealed class FakeOpenRouterHandler : HttpMessageHandler
{
    private readonly ConcurrentQueue<SentRequest> _requests = new();

    public IReadOnlyList<SentRequest> Requests => _requests.ToList();

    public IReadOnlyList<SentRequest> ChatRequests =>
        _requests.Where(r => r.Address.AbsolutePath.EndsWith("/chat/completions", StringComparison.Ordinal)).ToList();

    public string[] Tables { get; set; } = ["loja.clientes"];

    public string Answer { get; set; } = SqlAnswer("SELECT c.nome FROM loja.clientes c ORDER BY c.id");

    public string Explanation { get; set; } = """{"explanation":"Explicação de teste."}""";

    public bool HangExplanation { get; set; }

    public IReadOnlyList<SentRequest> ExplanationRequests =>
        ChatRequests.Where(r => IsExplanation(r.Body)).ToList();

    public string Catalog { get; set; } = """{"data":[]}""";

    public HttpStatusCode? FailWith { get; set; }

    public bool Hang { get; set; }

    public int CatalogCalls { get; private set; }

    public static string SqlAnswer(string sql) =>
        JsonSerializer.Serialize(new { outcome = "sql", sql, explanation = (string?)null });

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null
            ? string.Empty
            : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = string.Join('\n', request.Headers.Select(h => $"{h.Key}: {string.Join(',', h.Value)}"));
        _requests.Enqueue(new SentRequest(request.RequestUri!, headers, body));

        if (Hang)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        if (HangExplanation && request.Method == HttpMethod.Post && IsExplanation(body))
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        if (FailWith is { } status)
        {
            return Response(status, "application/json", """{"error":{"code":0,"message":"DETALHE-DO-PROVEDOR"}}""");
        }

        if (request.Method == HttpMethod.Get)
        {
            CatalogCalls++;
            return Response(HttpStatusCode.OK, "application/json", Catalog);
        }

        return Response(HttpStatusCode.OK, "text/event-stream", Stream(body));
    }

    public static bool IsExplanation(string body)
    {
        using var sent = JsonDocument.Parse(body);
        if (sent.RootElement.TryGetProperty("tools", out _))
        {
            return false;
        }

        var user = sent.RootElement.GetProperty("messages").EnumerateArray()
            .First(m => m.GetProperty("role").GetString() == "user")
            .GetProperty("content").GetString()!;
        using var content = JsonDocument.Parse(user);
        return content.RootElement.TryGetProperty("rows", out _);
    }

    private string Stream(string body)
    {
        using var sent = JsonDocument.Parse(body);
        object delta;
        if (!sent.RootElement.TryGetProperty("tools", out _))
        {
            delta = new { content = IsExplanation(body) ? Explanation : Answer };
        }
        else if (sent.RootElement.GetProperty("messages").EnumerateArray()
                 .Any(m => m.GetProperty("role").GetString() == "tool"))
        {
            delta = new { content = "pronto" };
        }
        else
        {
            var arguments = JsonSerializer.Serialize(new { tables = Tables });
            delta = new
            {
                tool_calls = new[]
                {
                    new { index = 0, id = "call-1", function = new { name = "describe_tables", arguments } },
                },
            };
        }

        var first = JsonSerializer.Serialize(new { choices = new[] { new { index = 0, delta } } });
        var last = JsonSerializer.Serialize(new
        {
            choices = new[] { new { index = 0, delta = new { }, finish_reason = "stop" } },
            usage = new { prompt_tokens = 100, completion_tokens = 20, cost = 0.00025m },
        });
        return $"data: {first}\n\ndata: {last}\n\ndata: [DONE]\n\n";
    }

    private static HttpResponseMessage Response(HttpStatusCode status, string contentType, string body) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, contentType),
    };
}
