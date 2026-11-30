using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Application.Abstractions.Ai.Interfaces;
using QueryAI.Application.Abstractions.Ai.Models;
using QueryAI.Domain.AiModels.Entities;
using QueryAI.Domain.Common.Interfaces;
using QueryAI.Infrastructure.Ai.Settings;

namespace QueryAI.Infrastructure.Ai.Services;

internal sealed partial class OpenRouterModelCatalog(
    IHttpClientFactory clients,
    IOptions<OpenRouterSettings> options,
    IClock clock,
    ILogger<OpenRouterModelCatalog> logger) : IAiModelCatalog, IDisposable
{
    private const int MaxResponseBytes = 20 * 1024 * 1024;
    private const decimal TokensPerMillion = 1_000_000m;
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(15);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private IReadOnlyList<AiCatalogModel>? _models;
    private DateTimeOffset _readAt;

    public async Task<IReadOnlyList<AiCatalogModel>> ListAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_models is null || clock.UtcNow - _readAt >= Lifetime)
            {
                _models = await ReadAsync(cancellationToken);
                _readAt = clock.UtcNow;
            }

            return _models;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    private async Task<IReadOnlyList<AiCatalogModel>> ReadAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(RequestTimeout);
        try
        {
            using var client = clients.CreateClient(OpenRouterChatClient.HttpClientName);
            client.MaxResponseContentBufferSize = MaxResponseBytes;
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{settings.BaseUrl}/models");
            if (!string.IsNullOrWhiteSpace(settings.ApiKey))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
            }

            using var response = await client.SendAsync(request, deadline.Token);
            response.EnsureSuccessStatusCode();
            using var document = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(deadline.Token));
            return Interpret(document.RootElement);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException
            or InvalidOperationException or OperationCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var errorType = ex.GetType().Name;
            LogUnavailable(logger, errorType);
            throw new AiCatalogUnavailableException("The model catalog is unavailable.", ex);
        }
    }

    private static List<AiCatalogModel> Interpret(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("data", out var data)
            || data.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("Unexpected catalog format.");
        }

        return data.EnumerateArray().Select(Read).OfType<AiCatalogModel>().ToList();
    }

    private static AiCatalogModel? Read(JsonElement model)
    {
        if (model.ValueKind != JsonValueKind.Object || Text(model, "id") is not { } id || !AiModel.IsValidModelId(id))
        {
            return null;
        }

        var parameters = model.TryGetProperty("supported_parameters", out var supported)
            && supported.ValueKind == JsonValueKind.Array
                ? supported.EnumerateArray()
                    .Where(p => p.ValueKind == JsonValueKind.String)
                    .Select(p => p.GetString()!)
                    .ToHashSet(StringComparer.Ordinal)
                : [];

        return new AiCatalogModel(
            id,
            Text(model, "name") ?? id,
            Price(model, "prompt"),
            Price(model, "completion"),
            parameters.Contains("tools") && parameters.Contains("tool_choice"),
            parameters.Contains("structured_outputs"));
    }

    private static decimal? Price(JsonElement model, string name) =>
        model.TryGetProperty("pricing", out var pricing)
        && pricing.ValueKind == JsonValueKind.Object
        && Text(pricing, name) is { } text
        && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var perToken)
        && perToken is >= 0 and < 1_000
            ? perToken * TokensPerMillion
            : null;

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    [LoggerMessage(Level = LogLevel.Warning, Message = "AI model catalog unavailable error={ErrorType}")]
    private static partial void LogUnavailable(ILogger logger, string errorType);
}
