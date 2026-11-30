using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Application.Abstractions.Ai.Interfaces;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Infrastructure.Ai.Settings;

namespace QueryAI.Infrastructure.Ai.Services;

internal sealed partial class OpenRouterChatClient(
    IHttpClientFactory clients,
    IOptions<OpenRouterSettings> options,
    ILogger<OpenRouterChatClient> logger) : IAiChatClient
{
    public const string HttpClientName = "openrouter";

    private const int MaxErrorBodyCharacters = 64 * 1024;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.ApiKey);

    public bool AllowsDataCollection => options.Value.AllowDataCollection;

    public async Task<AiCompletion> CompleteAsync(AiChatRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var settings = options.Value;
        if (!IsConfigured)
        {
            throw new InvalidOperationException("The AI provider key is not configured.");
        }

        try
        {
            using var client = clients.CreateClient(HttpClientName);
            using var message = new HttpRequestMessage(HttpMethod.Post, $"{settings.BaseUrl}/chat/completions");
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
            message.Content = new StringContent(
                OpenRouterRequestBody.Write(request, settings.AllowDataCollection),
                Encoding.UTF8,
                "application/json");

            using var response = await client.SendAsync(
                message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var routingFailed = await IsRoutingFailureAsync(stream, cancellationToken);
                throw OpenRouterFailures.FromStatus(
                    (int)response.StatusCode, routingFailed, retryAfter: RetryAfter(response));
            }

            if (response.Content.Headers.ContentType?.MediaType != "text/event-stream")
            {
                throw await FromBodyAsync(stream, cancellationToken);
            }

            return await new OpenRouterStreamReader().ReadAsync(stream, cancellationToken);
        }
        catch (AiProviderException ex)
        {
            LogFailed(logger, ex.Status, ex.FailureCode);
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var failure = OpenRouterFailures.FromStatus(null);
            LogFailed(logger, failure.Status, failure.FailureCode);
            throw failure;
        }
    }

    private static TimeSpan? RetryAfter(HttpResponseMessage response) =>
        response.Headers.RetryAfter?.Delta is { } delta && delta > TimeSpan.Zero && delta < TimeSpan.FromDays(1)
            ? delta
            : null;

    private static async Task<string> ReadBodyAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var buffer = new char[MaxErrorBodyCharacters];
        var length = await reader.ReadBlockAsync(buffer, cancellationToken);
        return new string(buffer, 0, length);
    }

    private static async Task<bool> IsRoutingFailureAsync(Stream stream, CancellationToken cancellationToken)
    {
        var body = await ReadBodyAsync(stream, cancellationToken);
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("error", out var error)
                && error.ValueKind == JsonValueKind.Object
                && error.TryGetProperty("metadata", out var metadata)
                && metadata.ValueKind == JsonValueKind.Object
                && metadata.TryGetProperty("failed_routing_step", out _);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static async Task<AiProviderException> FromBodyAsync(Stream stream, CancellationToken cancellationToken)
    {
        var body = await ReadBodyAsync(stream, cancellationToken);
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("error", out var error)
                    ? OpenRouterFailures.FromError(error)
                    : OpenRouterFailures.FromStatus(null);
        }
        catch (JsonException)
        {
            return OpenRouterFailures.FromStatus(null);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "AI provider call failed status={Status} failure={FailureCode}")]
    private static partial void LogFailed(ILogger logger, QuestionStatus status, QuestionFailureCode? failureCode);
}
