using QueryAI.Domain.Common.Entities;
using QueryAI.Domain.Querying.Entities;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Domain.Questions.Entities;

public sealed class QuestionRecord : Entity
{
    public const int QuestionMaxLength = 2_000;
    public const int ModelIdMaxLength = 200;
    public const int ExplanationMaxLength = 2_000;

    private bool _explanationAdded;

    private QuestionRecord()
    {
        ConnectionName = string.Empty;
        Question = string.Empty;
    }

    public Guid ConnectionId { get; private set; }

    public string ConnectionName { get; private set; }

    public Guid? UserId { get; private set; }

    public string Question { get; private set; }

    public string? ModelId { get; private set; }

    public QuestionStatus Status { get; private set; }

    public QuestionFailureCode? FailureCode { get; private set; }

    public bool CalledProvider { get; private set; }

    public string? Sql { get; private set; }

    public string? Explanation { get; private set; }

    public int InputTokens { get; private set; }

    public int OutputTokens { get; private set; }

    public decimal Cost { get; private set; }

    public int ToolRounds { get; private set; }

    public long? DurationMs { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static QuestionRecord Start(
        Guid connectionId,
        string connectionName,
        Guid? userId,
        string question,
        string modelId,
        DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);

        var record = Create(connectionId, connectionName, userId, question, modelId, now);
        record.Status = QuestionStatus.Running;
        record.CalledProvider = true;
        return record;
    }

    public static QuestionRecord Refuse(
        Guid connectionId,
        string connectionName,
        Guid? userId,
        string question,
        string? modelId,
        QuestionFailureCode code,
        DateTimeOffset now)
    {
        var status = code switch
        {
            QuestionFailureCode.PerMinute or QuestionFailureCode.PerDay => QuestionStatus.LimitReached,
            QuestionFailureCode.NotConfigured or QuestionFailureCode.NoModel or QuestionFailureCode.ModelNotListed
                or QuestionFailureCode.StructureNeverRead or QuestionFailureCode.StructureOutdated
                or QuestionFailureCode.NothingReleased or QuestionFailureCode.StructureTooLarge =>
                QuestionStatus.Refused,
            _ => throw new ArgumentException("This code cannot refuse a question before the call.", nameof(code)),
        };

        var record = Create(connectionId, connectionName, userId, question, modelId, now);
        record.Status = status;
        record.FailureCode = code;
        record.DurationMs = 0;
        return record;
    }

    public void Complete(QuestionOutcome outcome, TimeSpan duration)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        if (Status != QuestionStatus.Running)
        {
            throw new InvalidOperationException("The record is already complete.");
        }

        if (!IsConsistent(outcome))
        {
            throw new ArgumentException("The outcome is not consistent with a started question.", nameof(outcome));
        }

        Status = outcome.Status;
        FailureCode = outcome.FailureCode;
        Sql = outcome.Status == QuestionStatus.Answered ? Storable(outcome.Sql!) : null;
        Explanation = outcome.Status == QuestionStatus.Unanswerable
            ? Shorten(Storable(outcome.Explanation!), ExplanationMaxLength)
            : null;
        InputTokens = outcome.Usage.InputTokens;
        OutputTokens = outcome.Usage.OutputTokens;
        Cost = outcome.Usage.Cost;
        ToolRounds = outcome.ToolRounds;
        DurationMs = (long)duration.TotalMilliseconds;
    }

    public void AddExplanationUsage(QuestionUsage usage)
    {
        ArgumentNullException.ThrowIfNull(usage);

        if (Status != QuestionStatus.Answered || _explanationAdded)
        {
            throw new InvalidOperationException("The explanation consumption cannot be added.");
        }

        _explanationAdded = true;
        InputTokens += usage.InputTokens;
        OutputTokens += usage.OutputTokens;
        Cost += usage.Cost;
    }

    private static bool IsConsistent(QuestionOutcome outcome) => outcome.Status switch
    {
        QuestionStatus.Answered => outcome.FailureCode is null
            && outcome.Sql is { Length: > 0 and <= QueryRecord.StatementMaxLength },
        QuestionStatus.Unanswerable => outcome.FailureCode is null && !string.IsNullOrWhiteSpace(outcome.Explanation),
        QuestionStatus.Refused => outcome.FailureCode == QuestionFailureCode.StructureTooLarge,
        QuestionStatus.ProviderFailed or QuestionStatus.InvalidResponse => outcome.FailureCode is not null,
        QuestionStatus.TimedOut or QuestionStatus.Cancelled => outcome.FailureCode is null,
        _ => false,
    };

    private static QuestionRecord Create(
        Guid connectionId,
        string connectionName,
        Guid? userId,
        string question,
        string? modelId,
        DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionName);
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        if (connectionName.Length > QueryRecord.ConnectionNameMaxLength)
        {
            throw new ArgumentException("Connection name is too long.", nameof(connectionName));
        }

        if (question.Length > QuestionMaxLength)
        {
            throw new ArgumentException("Question is too long.", nameof(question));
        }

        return new QuestionRecord
        {
            ConnectionId = connectionId,
            ConnectionName = connectionName,
            UserId = userId,
            Question = Storable(question),
            ModelId = modelId,
            CreatedAtUtc = now,
        };
    }

    private static string Storable(string text) => text.Replace('\0', '\uFFFD');

    private static string Shorten(string text, int length)
    {
        if (text.Length <= length)
        {
            return text;
        }

        return text[..(char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];
    }
}
