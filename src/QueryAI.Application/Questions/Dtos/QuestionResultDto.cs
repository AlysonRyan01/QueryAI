using System.Text.Json;
using QueryAI.Domain.Questions.Entities;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Errors;

namespace QueryAI.Application.Questions.Dtos;

public sealed record QuestionResultDto(
    Guid RecordId,
    QuestionStatus Status,
    string? Code,
    string? Message,
    string? Sql,
    string? Explanation,
    string? Model,
    int InputTokens,
    int OutputTokens,
    decimal Cost,
    long DurationMs,
    DateTimeOffset? RetryAtUtc,
    bool OffTopic = false)
{
    public static QuestionResultDto From(
        QuestionRecord record, DateTimeOffset? retryAtUtc = null, bool offTopic = false)
    {
        ArgumentNullException.ThrowIfNull(record);
        var message = record.FailureCode is { } code
            ? QuestionErrors.MessageFor(code)
            : record.Status == QuestionStatus.TimedOut ? QuestionErrors.TimedOut : null;

        return new QuestionResultDto(
            record.Id,
            record.Status,
            record.FailureCode is { } failure
                ? JsonNamingPolicy.SnakeCaseLower.ConvertName(failure.ToString())
                : null,
            message,
            record.Sql,
            record.Explanation,
            record.ModelId,
            record.InputTokens,
            record.OutputTokens,
            record.Cost,
            record.DurationMs ?? 0,
            retryAtUtc,
            offTopic);
    }
}
