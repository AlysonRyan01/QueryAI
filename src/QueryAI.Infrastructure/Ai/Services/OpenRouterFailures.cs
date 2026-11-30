using System.Text.Json;
using QueryAI.Application.Abstractions.Ai.Exceptions;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Infrastructure.Ai.Services;

internal static class OpenRouterFailures
{
    public static AiProviderException FromStatus(
        int? status, bool routingFailed = false, QuestionUsage? usage = null, TimeSpan? retryAfter = null)
    {
        if (status is 408 or 504 or 524)
        {
            return new AiProviderException(QuestionStatus.TimedOut, null, usage);
        }

        var code = status switch
        {
            401 => QuestionFailureCode.KeyRejected,
            402 => QuestionFailureCode.NoCredits,
            403 => QuestionFailureCode.ContentBlocked,
            404 when routingFailed => QuestionFailureCode.NoCompliantProvider,
            404 or 502 => QuestionFailureCode.ModelUnavailable,
            429 => QuestionFailureCode.ProviderRateLimited,
            503 => QuestionFailureCode.NoCompliantProvider,
            _ => QuestionFailureCode.ProviderError,
        };

        return new AiProviderException(QuestionStatus.ProviderFailed, code, usage, retryAfter);
    }

    public static AiProviderException FromError(JsonElement error, QuestionUsage? usage = null)
    {
        if (error.ValueKind != JsonValueKind.Object)
        {
            return FromStatus(null, usage: usage);
        }

        int? status = error.TryGetProperty("code", out var code)
            && code.ValueKind == JsonValueKind.Number
            && code.TryGetInt32(out var number)
                ? number
                : null;
        var routingFailed = error.TryGetProperty("metadata", out var metadata)
            && metadata.ValueKind == JsonValueKind.Object
            && metadata.TryGetProperty("failed_routing_step", out _);

        return FromStatus(status, routingFailed, usage);
    }

    public static AiProviderException UnexpectedFormat(QuestionUsage? usage = null) =>
        new(QuestionStatus.InvalidResponse, QuestionFailureCode.UnexpectedFormat, usage);
}
