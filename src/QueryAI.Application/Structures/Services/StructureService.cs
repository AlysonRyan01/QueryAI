using System.Diagnostics;
using Microsoft.Extensions.Logging;
using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Application.Abstractions.Databases.Models;
using QueryAI.Application.Abstractions.Persistence.Exceptions;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.Abstractions.Security.Interfaces;
using QueryAI.Application.Common.Extensions;
using QueryAI.Application.Structures.Dtos;
using QueryAI.Application.Structures.Requests;
using QueryAI.Application.Structures.Validations;
using QueryAI.Domain.Auditing.Enums;
using QueryAI.Domain.Common.Interfaces;
using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Errors;
using QueryAI.Domain.Connections.Models;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Errors;
using QueryAI.Domain.Structures.Policies;

namespace QueryAI.Application.Structures.Services;

public sealed partial class StructureService(
    IDatabaseConnectionRepository connections,
    IDatabaseStructureRepository structures,
    IEnumerable<ISchemaReader> readers,
    ICredentialProtector protector,
    IUnitOfWork unitOfWork,
    ISecurityAuditWriter audit,
    ICurrentUser currentUser,
    IClock clock,
    ILogger<StructureService> logger)
{
    private static readonly ExclusionRequestValidator ExclusionValidator = new();

    internal TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(60);

    public async Task<Result<StructureDto>> GetAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        var found = await FindSupportedAsync(connectionId, cancellationToken);
        if (found.IsFailure)
        {
            return found.Error;
        }

        var objects = await structures.ListAsync(connectionId, cancellationToken);
        return StructureDto.From(found.Value, objects);
    }

    public async Task<Result<StructureRefreshResultDto>> RefreshAsync(
        Guid connectionId, CancellationToken cancellationToken)
    {
        var found = await FindSupportedAsync(connectionId, cancellationToken);
        if (found.IsFailure)
        {
            return found.Error;
        }

        var connection = found.Value;
        var stopwatch = Stopwatch.StartNew();
        if (!protector.TryUnprotect(connection.PasswordCiphertext, connection.Id, out var password))
        {
            return Failed(connectionId, StructureReadStatus.CredentialsUnreadable, stopwatch);
        }

        var access = connection.Access;
        SchemaReadResult read;
        try
        {
            read = await ReadAsync(access, password, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            LogCancelledRead(connectionId, stopwatch);
            throw;
        }

        LogRead(connectionId, read, stopwatch);
        if (read.Status != StructureReadStatus.Succeeded)
        {
            return new StructureRefreshResultDto(read.Status, Summary: null);
        }

        if (!await connections.ReloadAsync(connection, cancellationToken))
        {
            return ConnectionErrors.NotFound;
        }

        if (connection.Access != access)
        {
            return StructureErrors.Changed;
        }

        var current = await structures.ListAsync(connectionId, cancellationToken);
        var merge = StructureMerge.Apply(connectionId, current, read.Objects);
        structures.RemoveRange(merge.ObjectsToRemove);
        structures.AddRange(merge.ObjectsToAdd);
        connection.MarkStructureRead(clock.UtcNow);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is DuplicateKeyException or ConcurrencyConflictException)
        {
            return StructureErrors.Changed;
        }

        return new StructureRefreshResultDto(read.Status, StructureSummaryDto.From(merge.Summary));
    }

    public async Task<Result> SetObjectExclusionAsync(
        Guid connectionId, Guid objectId, ExclusionRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await ExclusionValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var found = await FindSupportedAsync(connectionId, cancellationToken);
        if (found.IsFailure)
        {
            return found.Error;
        }

        var databaseObject = await structures.GetObjectAsync(connectionId, objectId, cancellationToken);
        if (databaseObject is null)
        {
            return StructureErrors.ItemNotFound;
        }

        var isExcluded = request.IsExcluded!.Value;
        return databaseObject.SetExclusion(isExcluded)
            ? await SaveScopeAsync(
                found.Value, $"{databaseObject.SchemaName}.{databaseObject.Name}", isExcluded, cancellationToken)
            : Result.Success();
    }

    public async Task<Result> SetColumnExclusionAsync(
        Guid connectionId, Guid columnId, ExclusionRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await ExclusionValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var found = await FindSupportedAsync(connectionId, cancellationToken);
        if (found.IsFailure)
        {
            return found.Error;
        }

        var owner = await structures.GetObjectByColumnAsync(connectionId, columnId, cancellationToken);
        var column = owner?.Columns.FirstOrDefault(c => c.Id == columnId);
        if (owner is null || column is null)
        {
            return StructureErrors.ItemNotFound;
        }

        var isExcluded = request.IsExcluded!.Value;
        return column.SetExclusion(isExcluded)
            ? await SaveScopeAsync(
                found.Value, $"{owner.SchemaName}.{owner.Name}.{column.Name}", isExcluded, cancellationToken)
            : Result.Success();
    }

    private async Task<Result> SaveScopeAsync(
        DatabaseConnection connection, string item, bool isExcluded, CancellationToken cancellationToken)
    {
        audit.Record(
            SecurityEventType.ConnectionScopeChanged,
            currentUser.UserId,
            targetUserId: null,
            new Dictionary<string, string>
            {
                ["connectionId"] = connection.Id.ToString(),
                ["connectionName"] = connection.Name,
                ["item"] = item,
                ["isExcluded"] = isExcluded ? "true" : "false",
            });

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return StructureErrors.Changed;
        }

        return Result.Success();
    }

    private async Task<Result<DatabaseConnection>> FindSupportedAsync(
        Guid connectionId, CancellationToken cancellationToken)
    {
        var connection = await connections.GetByIdAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return ConnectionErrors.NotFound;
        }

        return readers.Any(r => r.Kind == connection.Kind) ? connection : StructureErrors.NotSupported;
    }

    private async Task<SchemaReadResult> ReadAsync(
        ConnectionAccess access, string password, CancellationToken cancellationToken)
    {
        var reader = readers.Single(r => r.Kind == access.Kind);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(Timeout);

        try
        {
            return await reader.ReadAsync(access, password, deadline.Token).WaitAsync(deadline.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return SchemaReadResult.Failure(StructureReadStatus.TimedOut);
        }
    }

    private StructureRefreshResultDto Failed(Guid connectionId, StructureReadStatus status, Stopwatch stopwatch)
    {
        LogRead(connectionId, SchemaReadResult.Failure(status), stopwatch);
        return new StructureRefreshResultDto(status, Summary: null);
    }

    private void LogRead(Guid connectionId, SchemaReadResult read, Stopwatch stopwatch)
    {
        var userId = currentUser.UserId;
        var objectCount = read.Objects.Count;
        var columnCount = read.Objects.Sum(o => o.Columns.Count);
        var elapsed = stopwatch.ElapsedMilliseconds;
        LogFinished(logger, connectionId, userId, read.Status, objectCount, columnCount, elapsed);
    }

    private void LogCancelledRead(Guid connectionId, Stopwatch stopwatch)
    {
        var userId = currentUser.UserId;
        var elapsed = stopwatch.ElapsedMilliseconds;
        LogCancelled(logger, connectionId, userId, elapsed);
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Structure read cancelled connection={ConnectionId} user={UserId} elapsedMs={ElapsedMilliseconds}")]
    private static partial void LogCancelled(
        ILogger logger, Guid connectionId, Guid? userId, long elapsedMilliseconds);

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Structure read finished connection={ConnectionId} user={UserId} status={Status} objects={ObjectCount} columns={ColumnCount} elapsedMs={ElapsedMilliseconds}")]
    private static partial void LogFinished(
        ILogger logger,
        Guid connectionId,
        Guid? userId,
        StructureReadStatus status,
        int objectCount,
        int columnCount,
        long elapsedMilliseconds);
}
