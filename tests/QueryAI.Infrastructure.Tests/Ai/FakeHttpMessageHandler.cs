using System.Net;
using System.Text;

namespace QueryAI.Infrastructure.Tests.Ai;

internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    public Func<HttpResponseMessage> Respond { get; set; } = () => Stream(Sse.Done);

    public Stream? Hanging { get; set; }

    public List<CapturedRequest> Requests { get; } = [];

    public static HttpResponseMessage Stream(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "text/event-stream"),
    };

    public static HttpResponseMessage Json(HttpStatusCode status, string body) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null
            ? string.Empty
            : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = request.Headers
            .Concat(request.Content?.Headers.AsEnumerable() ?? [])
            .ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase);
        Requests.Add(new CapturedRequest(request.Method, request.RequestUri!, headers, body));

        if (Hanging is null)
        {
            return Respond();
        }

        var content = new StreamContent(Hanging);
        content.Headers.ContentType = new("text/event-stream");
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    }
}
