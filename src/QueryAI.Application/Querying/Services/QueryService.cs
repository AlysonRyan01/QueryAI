using System.Diagnostics;
using Microsoft.Extensions.Logging;
using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.Abstractions.Security.Interfaces;
using QueryAI.Application.Common.Extensions;
using QueryAI.Application.Querying.Dtos;
using QueryAI.Application.Querying.Requests;
using QueryAI.Application.Querying.Validations;
using QueryAI.Domain.Common.Interfaces;
using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Errors;
using QueryAI.Domain.Querying.Entities;
using QueryAI.Domain.Querying.Enums;
using QueryAI.Domain.Querying.Errors;
using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Questions.Enums;

namespace QueryAI.Application.Querying.Services;

public sealed partial class QueryService(
    IDatabaseConnectionRepository connections,
    IDatabaseStructureRepository structures,
    IQueryRecordRepository records,
    IQuestionRecordRepository questions,
    IEnumerable<ISqlValidator> validators,
    IEnumerable<ISqlExecutor> executors,
    ICredentialProtector protector,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    QueryMetrics metrics,
    ILogger<QueryService> logger)
{
    private static readonly ExecuteStatementRequestValidator RequestValidator = new();

    internal TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(45);

    public async Task<Result<ExecutionResultDto>> ExecuteAsync(
        Guid connectionId, ExecuteStatementRequest request, CancellationToken cancellationToken)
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

        var validator = validators.FirstOrDefault(v => v.Kind == connection.Kind);
        var executor = executors.FirstOrDefault(e => e.Kind == connection.Kind);
        if (validator is null || executor is null)
        {
            return QueryingErrors.NotSupported;
        }

        var statement = request.Statement!;
        var stopwatch = Stopwatch.StartNew();
        var questionId = await LinkedQuestionAsync(connection.Id, request, cancellationToken);
        var validation = await ValidateAsync(connection, validator, statement, cancellationToken);
        var record = QueryRecord.Start(
            connection.Id,
            connection.Name,
            currentUser.UserId,
            statement,
            validation.Accepted?.Statement,
            clock.UtcNow,
            questionId);
        records.Add(record);

        if (validation.Accepted is not { } accepted)
        {
            return await CompleteAsync(record, ExecutionResult.Rejected(validation.Rejection!, stopwatch.Elapsed));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (!protector.TryUnprotect(connection.PasswordCiphertext, connection.Id, out var password))
        {
            return await CompleteAsync(
                record, ExecutionResult.Unsuccessful(ExecutionStatus.CredentialsUnreadable, stopwatch.Elapsed));
        }

        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["ConnectionId"] = connection.Id,
            ["UserId"] = currentUser.UserId,
        });
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(Timeout);
        ExecutionResult result;
        try
        {
            result = await executor.ExecuteAsync(connection.Access, password, accepted, deadline.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            result = ExecutionResult.Unsuccessful(ExecutionStatus.TimedOut, stopwatch.Elapsed);
        }
        catch (OperationCanceledException)
        {
            await CompleteAsync(record, ExecutionResult.Unsuccessful(ExecutionStatus.Cancelled, stopwatch.Elapsed));
            throw;
        }
        catch (Exception)
        {
            await CompleteAsync(record, ExecutionResult.Unsuccessful(ExecutionStatus.Failed, stopwatch.Elapsed));
            throw;
        }

        return await CompleteAsync(record, result);
    }

    private async Task<Guid?> LinkedQuestionAsync(
        Guid connectionId, ExecuteStatementRequest request, CancellationToken cancellationToken)
    {
        if (request.QuestionId is not { } questionId)
        {
            return null;
        }

        var question = await questions.GetByIdAsync(questionId, cancellationToken);
        return question is { Status: QuestionStatus.Answered }
            && question.ConnectionId == connectionId
            && question.Sql == request.Statement
                ? question.Id
                : null;
    }

    private async Task<ValidationResult> ValidateAsync(
        DatabaseConnection connection, ISqlValidator validator, string statement, CancellationToken cancellationToken)
    {
        if (ExecutionScope.CheckStructure(connection) is { } unusable)
        {
            return ValidationResult.Reject(unusable);
        }

        var objects = await structures.ListAsync(connection.Id, cancellationToken);
        return validator.Validate(statement, ExecutionScope.From(objects));
    }

    private async Task<ExecutionResultDto> CompleteAsync(QueryRecord record, ExecutionResult result)
    {
        record.Complete(
            result.Status,
            result.Duration,
            result.Rejection?.Code,
            result.Message,
            result.Rows.Count,
            result.Truncated);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        metrics.Record(result.Status, result.Duration);
        Log(record, result);
        return ExecutionResultDto.From(record, result);
    }

    private void Log(QueryRecord record, ExecutionResult result)
    {
        var statement = record.ExecutedStatement ?? record.Statement;
        var rows = result.Rows.Count;
        var duration = (long)result.Duration.TotalMilliseconds;
        LogFinished(
            logger,
            record.ConnectionId,
            record.UserId,
            record.Status,
            record.RejectionCode,
            rows,
            duration,
            statement);
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Statement finished connection={ConnectionId} user={UserId} status={Status} rejection={RejectionCode} rows={RowCount} durationMs={DurationMs} statement={Statement}")]
    private static partial void LogFinished(
        ILogger logger,
        Guid connectionId,
        Guid? userId,
        ExecutionStatus status,
        RejectionCode? rejectionCode,
        int rowCount,
        long durationMs,
        string statement);
}
