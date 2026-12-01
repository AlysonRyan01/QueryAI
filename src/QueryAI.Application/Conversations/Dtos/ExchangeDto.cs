using QueryAI.Domain.Conversations.Entities;
using QueryAI.Domain.Conversations.Enums;

namespace QueryAI.Application.Conversations.Dtos;

public sealed record ExchangeDto(
    Guid Id,
    string Question,
    ExchangeStatus Status,
    string? Message,
    string? Sql,
    Guid? QuestionId,
    int? RowCount,
    bool ResultTruncated,
    ExplanationStatus ExplanationStatus,
    string? Explanation,
    int? RowsExplained,
    string? Model,
    int InputTokens,
    int OutputTokens,
    decimal Cost,
    DateTimeOffset CreatedAtUtc)
{
    public static ExchangeDto From(ConversationExchange exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        return new ExchangeDto(
            exchange.Id,
            exchange.Question,
            exchange.Status,
            exchange.Message,
            exchange.Sql,
            exchange.QuestionRecordId,
            exchange.RowCount,
            exchange.ResultTruncated,
            exchange.ExplanationStatus,
            exchange.Explanation,
            exchange.RowsExplained,
            exchange.ModelId,
            exchange.InputTokens,
            exchange.OutputTokens,
            exchange.Cost,
            exchange.CreatedAtUtc);
    }
}
