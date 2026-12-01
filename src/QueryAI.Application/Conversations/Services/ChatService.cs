using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Application.Abstractions.Persistence.Exceptions;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.Abstractions.Security.Interfaces;
using QueryAI.Application.Common.Extensions;
using QueryAI.Application.Conversations.Dtos;
using QueryAI.Application.Conversations.Models;
using QueryAI.Application.Conversations.Policies;
using QueryAI.Application.Conversations.Requests;
using QueryAI.Application.Conversations.Validations;
using QueryAI.Application.Querying.Requests;
using QueryAI.Application.Querying.Services;
using QueryAI.Application.Questions.Dtos;
using QueryAI.Application.Questions.Models;
using QueryAI.Application.Questions.Requests;
using QueryAI.Application.Questions.Services;
using QueryAI.Domain.Common.Errors;
using QueryAI.Domain.Common.Interfaces;
using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Errors;
using QueryAI.Domain.Conversations.Entities;
using QueryAI.Domain.Conversations.Enums;
using QueryAI.Domain.Conversations.Errors;
using QueryAI.Domain.Querying.Enums;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Conversations.Services;

public sealed partial class ChatService(
    IDatabaseConnectionRepository connections,
    IConversationRepository conversations,
    IChatSettingsRepository settings,
    IAiModelRepository models,
    IQuestionRecordRepository questionRecords,
    IEnumerable<ISqlPromptRules> promptRules,
    QuestionService questions,
    QueryService queries,
    ExplanationService explanations,
    ConversationContext conversationContext,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    ILogger<ChatService> logger)
{
    private static readonly StartConversationRequestValidator StartValidator = new();
    private static readonly SendMessageRequestValidator MessageValidator = new();

    public async Task<Result<ChatReply>> StartAsync(
        StartConversationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await StartValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var (connection, error) = await FindConnectionAsync(request.ConnectionId, cancellationToken);
        if (connection is null)
        {
            return error!;
        }

        return new ChatReply(RunAsync(connection, null, request.Question!, request.ModelId, CancellationToken.None));
    }

    public async Task<Result<ChatReply>> ContinueAsync(
        Guid conversationId, SendMessageRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await MessageValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var conversation = await conversations.GetByIdAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return ConversationErrors.NotFound;
        }

        var (connection, error) = await FindConnectionAsync(conversation.ConnectionId, cancellationToken);
        if (connection is null)
        {
            return error!;
        }

        return new ChatReply(
            RunAsync(connection, conversation, request.Question!, request.ModelId, CancellationToken.None));
    }

    private async Task<(DatabaseConnection? Connection, Error? Error)> FindConnectionAsync(
        Guid connectionId, CancellationToken cancellationToken)
    {
        var connection = await connections.GetByIdAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return (null, ConnectionErrors.NotFound);
        }

        return promptRules.Any(r => r.Kind == connection.Kind)
            ? (connection, null)
            : (null, QueryingErrors.NotSupported);
    }

    private async IAsyncEnumerable<ChatEvent> RunAsync(
        DatabaseConnection connection,
        Conversation? existing,
        string question,
        Guid? modelId,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var turn = await OpenAsync(connection, existing, question, modelId, cancellationToken);
        try
        {
            yield return new ChatEvent(
                "started", new ChatStartedDto(turn.Conversation.Id, turn.Exchange.Id, turn.Conversation.Title));

            yield return await GuardAsync(turn, () => AskAsync(turn, cancellationToken));

            if (!turn.Failed && turn.Exchange.Status == ExchangeStatus.Pending)
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return await GuardAsync(turn, () => ExecuteAsync(turn, cancellationToken));
            }

            if (!turn.Failed && turn.Exchange.Status == ExchangeStatus.Completed)
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return await GuardAsync(turn, () => ExplainAsync(turn, cancellationToken));
            }

            if (!turn.Failed)
            {
                var exchange = turn.Exchange;
                yield return new ChatEvent(
                    "done",
                    new ChatDoneDto(exchange.Status, exchange.InputTokens, exchange.OutputTokens, exchange.Cost));
            }
        }
        finally
        {
            await CloseAsync(turn);
        }
    }

    private async Task<ChatTurn> OpenAsync(
        DatabaseConnection connection,
        Conversation? existing,
        string question,
        Guid? modelId,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var conversation = existing
            ?? Conversation.Start(connection.Id, connection.Name, currentUser.UserId, question, now);
        if (existing is null)
        {
            conversations.Add(conversation);
        }
        else
        {
            conversation.Touch(now);
        }

        var exchange = ConversationExchange.Start(conversation.Id, question, now);
        conversations.AddExchange(exchange);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ChatTurn(connection, conversation, exchange, modelId);
    }

    private async Task<ChatEvent> GuardAsync(ChatTurn turn, Func<Task<ChatEvent>> stage)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["ConversationId"] = turn.Conversation.Id,
        });
        try
        {
            return await stage();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var errorType = ex.GetType().Name;
            LogStageFailed(logger, turn.Conversation.Id, turn.Exchange.Id, errorType);
            return await FailAsync(turn, "internal_error", ChatMessages.Unfinished);
        }
    }

    private async Task<ChatEvent> AskAsync(ChatTurn turn, CancellationToken cancellationToken)
    {
        var exchange = turn.Exchange;
        var history = await conversationContext.BuildAsync(
            turn.Connection, turn.Conversation.Id, exchange.Id, cancellationToken);
        var asked = await questions.AskAsync(
            turn.Connection.Id,
            new AskQuestionRequest(exchange.Question, turn.ModelId),
            new QuestionContext(id => turn.QuestionRecordId = id, history),
            cancellationToken);
        if (asked.IsFailure)
        {
            return await FailAsync(turn, asked.Error.Code, asked.Error.Message);
        }

        var answer = asked.Value;
        var usage = new QuestionUsage(answer.InputTokens, answer.OutputTokens, answer.Cost);
        var message = answer.Message ?? answer.Explanation;
        if (answer.Status == QuestionStatus.Answered)
        {
            exchange.RecordStatement(answer.Sql!, answer.Model, answer.RecordId, usage);
        }
        else
        {
            exchange.RecordQuestion(answer.Model, answer.RecordId, usage);
            exchange.Conclude(StatusOf(answer), message);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ChatEvent(
            "statement",
            new ChatStatementDto(
                answer.Status, answer.Code, message, answer.Sql, answer.RecordId, answer.Model, answer.RetryAtUtc));
    }

    private async Task<ChatEvent> ExecuteAsync(ChatTurn turn, CancellationToken cancellationToken)
    {
        var exchange = turn.Exchange;
        var executed = await queries.ExecuteAsync(
            turn.Connection.Id,
            new ExecuteStatementRequest(exchange.Sql, turn.QuestionRecordId),
            cancellationToken);
        if (executed.IsFailure)
        {
            return await FailAsync(turn, executed.Error.Code, executed.Error.Message);
        }

        var result = executed.Value;
        turn.Execution = result;
        switch (result.Status)
        {
            case ExecutionStatus.Succeeded:
                exchange.Complete(result.RecordId, result.Rows.Count, result.Truncated);
                break;
            case ExecutionStatus.Rejected:
                exchange.Conclude(ExchangeStatus.Rejected, result.Rejection?.Message, result.RecordId);
                break;
            default:
                var status = result.Status == ExecutionStatus.TimedOut
                    ? ExchangeStatus.TimedOut
                    : ExchangeStatus.ExecutionFailed;
                exchange.Conclude(status, ChatMessages.ExecutionFailure(result.Status), result.RecordId);
                break;
        }

        await unitOfWork.SaveChangesAsync(CancellationToken.None);
        return new ChatEvent("result", result);
    }

    private async Task<ChatEvent> ExplainAsync(ChatTurn turn, CancellationToken cancellationToken)
    {
        var exchange = turn.Exchange;
        var saved = await settings.GetAsync(cancellationToken);
        var explanation = saved is { ExplanationEnabled: false }
            ? new ExplanationResult(
                ExplanationStatus.Disabled, null, null, false, ChatMessages.ExplanationDisabled, QuestionUsage.None)
            : await RequestExplanationAsync(turn, cancellationToken);

        exchange.Explain(explanation.Status, explanation.Text, explanation.RowsExplained);
        if (explanation.Usage != QuestionUsage.None)
        {
            exchange.AddUsage(explanation.Usage);
            var record = await questionRecords.FindForUpdateAsync(
                exchange.QuestionRecordId!.Value, CancellationToken.None);
            record?.AddExplanationUsage(explanation.Usage);
        }

        await unitOfWork.SaveChangesAsync(CancellationToken.None);
        return new ChatEvent(
            "explanation",
            new ChatExplanationDto(
                explanation.Status,
                explanation.Text,
                explanation.RowsExplained,
                explanation.Partial,
                explanation.Message));
    }

    private async Task<ExplanationResult> RequestExplanationAsync(ChatTurn turn, CancellationToken cancellationToken)
    {
        var exchange = turn.Exchange;
        var result = turn.Execution!;
        var listed = await models.ListAsync(cancellationToken);
        var structured = listed.FirstOrDefault(m => m.ModelId == exchange.ModelId)?.StructuredOutput ?? false;

        return await explanations.ExplainAsync(
            new ExplanationRequest(
                exchange.Question,
                exchange.Sql!,
                result.Columns,
                result.Rows,
                result.Truncated,
                exchange.ModelId!,
                structured),
            cancellationToken);
    }

    private async Task<ChatEvent> FailAsync(ChatTurn turn, string code, string message)
    {
        turn.Failed = true;
        var exchange = turn.Exchange;
        if (exchange.Status == ExchangeStatus.Pending)
        {
            exchange.Conclude(
                exchange.Sql is null ? ExchangeStatus.ProviderFailed : ExchangeStatus.ExecutionFailed, message);
        }
        else if (exchange.Status == ExchangeStatus.Completed && exchange.ExplanationStatus == ExplanationStatus.None)
        {
            exchange.Explain(ExplanationStatus.Unavailable, null, null);
        }

        await SaveUnlessDeletedAsync();
        return new ChatEvent("failed", new ChatFailedDto(code, message));
    }

    private async Task CloseAsync(ChatTurn turn)
    {
        var exchange = turn.Exchange;
        if (exchange.Status == ExchangeStatus.Pending)
        {
            if (exchange.QuestionRecordId is null
                && turn.QuestionRecordId is { } recordId
                && await questionRecords.FindForUpdateAsync(recordId, CancellationToken.None) is { } record)
            {
                exchange.RecordQuestion(
                    record.ModelId,
                    record.Id,
                    new QuestionUsage(record.InputTokens, record.OutputTokens, record.Cost));
            }

            exchange.Conclude(ExchangeStatus.Cancelled, ChatMessages.Cancelled);
            await SaveUnlessDeletedAsync();
        }
        else if (exchange.Status == ExchangeStatus.Completed && exchange.ExplanationStatus == ExplanationStatus.None)
        {
            exchange.Explain(ExplanationStatus.Cancelled, null, null);
            await SaveUnlessDeletedAsync();
        }

        LogFinished(
            logger,
            turn.Conversation.Id,
            exchange.Id,
            exchange.Status,
            exchange.ExplanationStatus,
            exchange.RowsExplained,
            exchange.InputTokens,
            exchange.OutputTokens,
            exchange.Cost);
    }

    private async Task SaveUnlessDeletedAsync()
    {
        try
        {
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }
        catch (ConcurrencyConflictException)
        {
            LogDeleted(logger);
        }
    }

    private static ExchangeStatus StatusOf(QuestionResultDto answer) => answer.Status switch
    {
        QuestionStatus.Unanswerable => answer.OffTopic ? ExchangeStatus.OffTopic : ExchangeStatus.Unanswerable,
        QuestionStatus.Refused => ExchangeStatus.Refused,
        QuestionStatus.LimitReached => ExchangeStatus.LimitReached,
        QuestionStatus.InvalidResponse => ExchangeStatus.InvalidResponse,
        QuestionStatus.TimedOut => ExchangeStatus.TimedOut,
        _ => ExchangeStatus.ProviderFailed,
    };

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Chat exchange finished conversation={ConversationId} exchange={ExchangeId} status={Status} explanation={ExplanationStatus} rowsExplained={RowsExplained} inputTokens={InputTokens} outputTokens={OutputTokens} cost={Cost}")]
    private static partial void LogFinished(
        ILogger logger,
        Guid conversationId,
        Guid exchangeId,
        ExchangeStatus status,
        ExplanationStatus explanationStatus,
        int? rowsExplained,
        int inputTokens,
        int outputTokens,
        decimal cost);

    [LoggerMessage(Level = LogLevel.Information, Message = "Chat conversation was removed while answering")]
    private static partial void LogDeleted(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error,
        Message = "Chat stage failed conversation={ConversationId} exchange={ExchangeId} error={ErrorType}")]
    private static partial void LogStageFailed(
        ILogger logger, Guid conversationId, Guid exchangeId, string errorType);
}
