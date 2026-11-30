using Microsoft.Extensions.Logging;
using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.Abstractions.Security.Interfaces;
using QueryAI.Application.Common.Extensions;
using QueryAI.Application.Connections.Dtos;
using QueryAI.Application.Connections.Requests;
using QueryAI.Application.Connections.Validations;
using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Connections.Enums;
using QueryAI.Domain.Connections.Errors;
using QueryAI.Domain.Connections.Models;

namespace QueryAI.Application.Connections.Services;

public sealed partial class ConnectionTestService(
    IDatabaseConnectionRepository connections,
    ICredentialProtector protector,
    IEnumerable<IDatabaseProvider> providers,
    ILogger<ConnectionTestService> logger)
{
    private static readonly ConnectionAccessRequestValidator AccessValidator = new();

    internal TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(14);

    public async Task<Result<ConnectionTestResultDto>> TestDraftAsync(
        ConnectionAccessRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await AccessValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        return await ProbeAsync(
            connectionId: null, request.ToValidatedAccess(), request.Password!, cancellationToken);
    }

    public async Task<Result<ConnectionTestResultDto>> TestSavedAsync(Guid id, CancellationToken cancellationToken)
    {
        var connection = await connections.GetByIdAsync(id, cancellationToken);
        if (connection is null)
        {
            return ConnectionErrors.NotFound;
        }

        if (!protector.TryUnprotect(connection.PasswordCiphertext, connection.Id, out var password))
        {
            LogFinished(logger, id, connection.Kind, connection.Host, connection.Port,
                ConnectionTestStatus.CredentialsUnreadable);
            return new ConnectionTestResultDto(ConnectionTestStatus.CredentialsUnreadable);
        }

        return await ProbeAsync(id, connection.Access, password, cancellationToken);
    }

    private async Task<ConnectionTestResultDto> ProbeAsync(
        Guid? connectionId, ConnectionAccess access, string password, CancellationToken cancellationToken)
    {
        var provider = providers.Single(p => p.Kind == access.Kind);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(Timeout);

        ConnectionTestStatus status;
        try
        {
            status = await provider.TestAsync(access, password, deadline.Token).WaitAsync(deadline.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            status = ConnectionTestStatus.Unreachable;
        }

        LogFinished(logger, connectionId, access.Kind, access.Host, access.Port, status);
        return new ConnectionTestResultDto(status);
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Connection test finished connection={ConnectionId} kind={ConnectionKind} host={Host} port={Port} status={Status}")]
    private static partial void LogFinished(
        ILogger logger, Guid? connectionId, DatabaseKind connectionKind, string host, int port, ConnectionTestStatus status);
}
