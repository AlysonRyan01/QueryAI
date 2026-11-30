using QueryAI.Application.Abstractions.Persistence.Exceptions;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.Abstractions.Security.Interfaces;
using QueryAI.Application.Common.Extensions;
using QueryAI.Application.Connections.Dtos;
using QueryAI.Application.Connections.Requests;
using QueryAI.Application.Connections.Validations;
using QueryAI.Domain.Auditing.Enums;
using QueryAI.Domain.Common.Interfaces;
using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Connections.Errors;

namespace QueryAI.Application.Connections.Services;

public sealed class ConnectionService(
    IDatabaseConnectionRepository connections,
    IUnitOfWork unitOfWork,
    ICredentialProtector protector,
    ISecurityAuditWriter audit,
    ICurrentUser currentUser,
    IClock clock)
{
    private static readonly SaveConnectionRequestValidator SaveValidator = new();

    public async Task<IReadOnlyList<ConnectionDto>> ListAsync(CancellationToken cancellationToken) =>
        (await connections.ListAsync(cancellationToken)).Select(ConnectionDto.From).ToList();

    public async Task<Result<ConnectionDto>> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await connections.GetByIdAsync(id, cancellationToken) is { } connection
            ? ConnectionDto.From(connection)
            : ConnectionErrors.NotFound;

    public async Task<Result<ConnectionDto>> CreateAsync(
        SaveConnectionRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await SaveValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var normalizedName = DatabaseConnection.NormalizeName(request.Name!);
        if (await connections.NameExistsAsync(normalizedName, exceptId: null, cancellationToken))
        {
            return ConnectionErrors.NameTaken;
        }

        var connection = DatabaseConnection.Create(
            request.Name!, request.Description, request.ToValidatedAccess(), clock.UtcNow);
        connection.SetPassword(protector.Protect(request.Password!, connection.Id));
        connections.Add(connection);
        Record(SecurityEventType.ConnectionCreated, connection);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateKeyException)
        {
            return ConnectionErrors.NameTaken;
        }

        return ConnectionDto.From(connection);
    }

    public async Task<Result<ConnectionDto>> UpdateAsync(
        Guid id, SaveConnectionRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await SaveValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var connection = await connections.GetByIdAsync(id, cancellationToken);
        if (connection is null)
        {
            return ConnectionErrors.NotFound;
        }

        var normalizedName = DatabaseConnection.NormalizeName(request.Name!);
        if (await connections.NameExistsAsync(normalizedName, id, cancellationToken))
        {
            return ConnectionErrors.NameTaken;
        }

        connection.Update(request.Name!, request.Description, request.ToValidatedAccess(), clock.UtcNow);
        connection.SetPassword(protector.Protect(request.Password!, connection.Id));
        Record(SecurityEventType.ConnectionUpdated, connection);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateKeyException)
        {
            return ConnectionErrors.NameTaken;
        }
        catch (ConcurrencyConflictException)
        {
            return ConnectionErrors.NotFound;
        }

        return ConnectionDto.From(connection);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var connection = await connections.GetByIdAsync(id, cancellationToken);
        if (connection is null)
        {
            return ConnectionErrors.NotFound;
        }

        connections.Remove(connection);
        Record(SecurityEventType.ConnectionRemoved, connection);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return ConnectionErrors.NotFound;
        }

        return Result.Success();
    }

    private void Record(SecurityEventType eventType, DatabaseConnection connection) =>
        audit.Record(
            eventType,
            currentUser.UserId,
            targetUserId: null,
            new Dictionary<string, string>
            {
                ["connectionId"] = connection.Id.ToString(),
                ["connectionName"] = connection.Name,
            });
}
