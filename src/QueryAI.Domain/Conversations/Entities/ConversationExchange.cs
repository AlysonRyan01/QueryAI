using QueryAI.Domain.Common.Entities;
using QueryAI.Domain.Conversations.Enums;
using QueryAI.Domain.Conversations.Policies;
using QueryAI.Domain.Questions.Entities;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Domain.Conversations.Entities;

public sealed class ConversationExchange : Entity
{
    public const int ExplanationMaxLength = 4_000;

    private ConversationExchange()
    {
        Question = string.Empty;
    }

    public Guid ConversationId { get; private set; }

    public string Question { get; private set; }

    public ExchangeStatus Status { get; private set; }

    public string? Message { get; private set; }

    public string? Sql { get; private set; }

    public int? RowCount { get; private set; }

    public bool ResultTruncated { get; private set; }

    public ExplanationStatus ExplanationStatus { get; private set; }

    public string? Explanation { get; private set; }

    public int? RowsExplained { get; private set; }

    public string? ModelId { get; private set; }

    public Guid? QuestionRecordId { get; private set; }

    public Guid? QueryRecordId { get; private set; }

    public int InputTokens { get; private set; }

    public int OutputTokens { get; private set; }

    public decimal Cost { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static ConversationExchange Start(Guid conversationId, string question, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        if (question.Length > QuestionRecord.QuestionMaxLength)
        {
            throw new ArgumentException("Question is too long.", nameof(question));
        }

        return new ConversationExchange
        {
            ConversationId = conversationId,
            Question = StoredText.Clean(question),
            CreatedAtUtc = now,
        };
    }

    public void RecordQuestion(string? modelId, Guid questionRecordId, QuestionUsage usage)
    {
        EnsurePending();
        ModelId = modelId;
        QuestionRecordId = questionRecordId;
        AddUsage(usage);
    }

    public void RecordStatement(string sql, string? modelId, Guid questionRecordId, QuestionUsage usage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        RecordQuestion(modelId, questionRecordId, usage);
        Sql = StoredText.Clean(sql);
    }

    public void Complete(Guid queryRecordId, int rowCount, bool truncated)
    {
        EnsurePending();
        if (Sql is null)
        {
            throw new InvalidOperationException("There is no statement to complete.");
        }

        Status = ExchangeStatus.Completed;
        QueryRecordId = queryRecordId;
        RowCount = rowCount;
        ResultTruncated = truncated;
    }

    public void Conclude(ExchangeStatus status, string? message, Guid? queryRecordId = null)
    {
        EnsurePending();
        var needsStatement = status is ExchangeStatus.Rejected or ExchangeStatus.ExecutionFailed;
        if (status is ExchangeStatus.Pending or ExchangeStatus.Completed || (needsStatement && Sql is null))
        {
            throw new ArgumentException("The exchange cannot end in this status.", nameof(status));
        }

        Status = status;
        Message = message is null ? null : StoredText.Clean(message);
        QueryRecordId = queryRecordId;
    }

    public void Explain(ExplanationStatus status, string? text, int? rows)
    {
        if (Status != ExchangeStatus.Completed || ExplanationStatus != ExplanationStatus.None)
        {
            throw new InvalidOperationException("The exchange cannot be explained.");
        }

        var generated = status == ExplanationStatus.Generated;
        if (status == ExplanationStatus.None
            || (generated && (string.IsNullOrWhiteSpace(text) || text.Length > ExplanationMaxLength || rows is null)))
        {
            throw new ArgumentException("The explanation is not valid.", nameof(status));
        }

        ExplanationStatus = status;
        Explanation = generated ? StoredText.Clean(text!) : null;
        RowsExplained = generated ? rows : null;
    }

    public void AddUsage(QuestionUsage usage)
    {
        ArgumentNullException.ThrowIfNull(usage);
        InputTokens += usage.InputTokens;
        OutputTokens += usage.OutputTokens;
        Cost += usage.Cost;
    }

    private void EnsurePending()
    {
        if (Status != ExchangeStatus.Pending)
        {
            throw new InvalidOperationException("The exchange is already complete.");
        }
    }
}
