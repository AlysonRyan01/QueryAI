using System.Diagnostics;
using Microsoft.Extensions.Logging;
using QueryAI.Application.Abstractions.Ai.Interfaces;
using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.Abstractions.Security.Interfaces;
using QueryAI.Application.Common.Extensions;
using QueryAI.Application.Questions.Dtos;
using QueryAI.Application.Questions.Models;
using QueryAI.Application.Questions.Policies;
using QueryAI.Application.Questions.Requests;
using QueryAI.Application.Questions.Settings;
using QueryAI.Application.Questions.Validations;
using QueryAI.Domain.AiModels.Entities;
using QueryAI.Domain.Common.Interfaces;
using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Errors;
using QueryAI.Domain.Querying.Enums;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Questions.Entities;
using QueryAI.Domain.Questions.Enums;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Questions.Services;

public sealed partial class QuestionService(
    IDatabaseConnectionRepository connections,
    IDatabaseStructureRepository structures,
    IAiModelRepository models,
    IQuestionRecordRepository records,
    IEnumerable<ISqlPromptRules> promptRules,
    IAiChatClient chat,
    SqlGenerationService generation,
    QuestionAdmission admission,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    QuestionLimitSettings limits,
    QuestionMetrics metrics,
    ILogger<QuestionService> logger)
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

    private static readonly AskQuestionRequestValidator RequestValidator = new();
    private static readonly TimeSpan MinuteWindow = TimeSpan.FromSeconds(60);

    internal TimeSpan Timeout { get; init; } = DefaultTimeout;

    public Task<Result<QuestionResultDto>> AskAsync(
        Guid connectionId, AskQuestionRequest request, CancellationToken cancellationToken) =>
        AskAsync(connectionId, request, null, cancellationToken);

    public async Task<Result<QuestionResultDto>> AskAsync(
        Guid connectionId,
        AskQuestionRequest request,
        QuestionContext? context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await RequestValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var connection = await connections.GetByIdAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return ConnectionErrors.NotFound;
        }

        var rules = promptRules.FirstOrDefault(r => r.Kind == connection.Kind);
        if (rules is null)
        {
            return QueryingErrors.NotSupported;
        }

        var question = request.Question!;
        if (!chat.IsConfigured)
        {
            return await RefuseAsync(
                connection, question, null, QuestionFailureCode.NotConfigured, context, cancellationToken);
        }

        var listed = await models.ListAsync(cancellationToken);
        var model = request.ModelId is { } chosen
            ? listed.FirstOrDefault(m => m.Id == chosen)
            : listed.FirstOrDefault(m => m.IsDefault);
        if (model is null)
        {
            var code = request.ModelId is null ? QuestionFailureCode.NoModel : QuestionFailureCode.ModelNotListed;
            return await RefuseAsync(connection, question, null, code, context, cancellationToken);
        }

        if (ExecutionScope.CheckStructure(connection) is { } unusable)
        {
            var code = unusable.Code == RejectionCode.StructureNeverRead
                ? QuestionFailureCode.StructureNeverRead
                : QuestionFailureCode.StructureOutdated;
            return await RefuseAsync(connection, question, model, code, context, cancellationToken);
        }

        var released = ExecutionScope.From(await structures.ListAsync(connection.Id, cancellationToken)).Released;
        if (released.Count == 0)
        {
            return await RefuseAsync(
                connection, question, model, QuestionFailureCode.NothingReleased, context, cancellationToken);
        }

        if (StructureContext.TableList(question, released).Length > limits.MaxContextCharacters)
        {
            return await RefuseAsync(
                connection, question, model, QuestionFailureCode.StructureTooLarge, context, cancellationToken);
        }

        var input = new GenerationInput(
            question,
            model.ModelId,
            model.StructuredOutput,
            released,
            rules.Text,
            FromChat: context is not null,
            History: context?.History);
        var (record, limit) = await admission.RunAsync(
            () => AdmitAsync(connection, question, model.ModelId, cancellationToken), cancellationToken);
        context?.RecordCreated?.Invoke(record.Id);
        if (limit is not null)
        {
            Report(record);
            return QuestionResultDto.From(record, limit.RetryAtUtc);
        }

        return await GenerateAsync(record, input, cancellationToken);
    }

    private async Task<(QuestionRecord Record, ReachedLimit? Limit)> AdmitAsync(
        DatabaseConnection connection, string question, string modelId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var limit = await FindReachedLimitAsync(now, cancellationToken);
        var record = limit is null
            ? QuestionRecord.Start(connection.Id, connection.Name, currentUser.UserId, question, modelId, now)
            : QuestionRecord.Refuse(
                connection.Id, connection.Name, currentUser.UserId, question, modelId, limit.Code, now);
        records.Add(record);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (record, limit);
    }

    private async Task<ReachedLimit?> FindReachedLimitAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        if (await records.CountCalledSinceAsync(today, cancellationToken) >= limits.QuestionsPerDay)
        {
            return new ReachedLimit(QuestionFailureCode.PerDay, today.AddDays(1));
        }

        var windowStart = now.ToUniversalTime().Subtract(MinuteWindow).AddMilliseconds(1);
        if (await records.CountCalledSinceAsync(windowStart, cancellationToken) < limits.QuestionsPerMinute)
        {
            return null;
        }

        var oldest = await records.FirstCalledSinceAsync(windowStart, cancellationToken) ?? now;
        return new ReachedLimit(QuestionFailureCode.PerMinute, oldest.Add(MinuteWindow));
    }

    private async Task<QuestionResultDto> GenerateAsync(
        QuestionRecord record, GenerationInput input, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var progress = new GenerationProgress();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(Timeout);
        GenerationResult result;
        try
        {
            result = await generation.GenerateAsync(input, progress, deadline.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            result = new GenerationResult(QuestionOutcome.Failed(
                QuestionStatus.TimedOut, null, progress.Usage, progress.ToolRounds));
        }
        catch (OperationCanceledException)
        {
            await CompleteAsync(
                record, QuestionOutcome.Cancelled(progress.Usage, progress.ToolRounds), stopwatch.Elapsed);
            throw;
        }
        catch (Exception)
        {
            await CompleteAsync(
                record,
                QuestionOutcome.Failed(
                    QuestionStatus.ProviderFailed,
                    QuestionFailureCode.ProviderError,
                    progress.Usage,
                    progress.ToolRounds),
                stopwatch.Elapsed);
            throw;
        }

        await CompleteAsync(record, result.Outcome, stopwatch.Elapsed);
        return QuestionResultDto.From(
            record, result.RetryAfter is { } wait ? clock.UtcNow.Add(wait) : null, result.OffTopic);
    }

    private async Task<QuestionResultDto> RefuseAsync(
        DatabaseConnection connection,
        string question,
        AiModel? model,
        QuestionFailureCode code,
        QuestionContext? context,
        CancellationToken cancellationToken)
    {
        var record = QuestionRecord.Refuse(
            connection.Id, connection.Name, currentUser.UserId, question, model?.ModelId, code, clock.UtcNow);
        records.Add(record);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        context?.RecordCreated?.Invoke(record.Id);
        Report(record);
        return QuestionResultDto.From(record);
    }

    private async Task CompleteAsync(QuestionRecord record, QuestionOutcome outcome, TimeSpan duration)
    {
        record.Complete(outcome, duration);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);
        Report(record);
    }

    private void Report(QuestionRecord record)
    {
        metrics.Record(record);
        LogFinished(
            logger,
            record.Id,
            record.ConnectionId,
            record.UserId,
            record.ModelId,
            record.Status,
            record.FailureCode,
            record.InputTokens,
            record.OutputTokens,
            record.Cost,
            record.DurationMs,
            record.Sql);
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Question finished question={QuestionId} connection={ConnectionId} user={UserId} model={ModelId} status={Status} failure={FailureCode} inputTokens={InputTokens} outputTokens={OutputTokens} cost={Cost} durationMs={DurationMs} statement={Statement}")]
    private static partial void LogFinished(
        ILogger logger,
        Guid questionId,
        Guid connectionId,
        Guid? userId,
        string? modelId,
        QuestionStatus status,
        QuestionFailureCode? failureCode,
        int inputTokens,
        int outputTokens,
        decimal cost,
        long? durationMs,
        string? statement);
}
