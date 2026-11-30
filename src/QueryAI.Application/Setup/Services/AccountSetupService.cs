using QueryAI.Application.Abstractions.Persistence.Exceptions;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.Abstractions.Security.Interfaces;
using QueryAI.Application.Auth.Dtos;
using QueryAI.Application.Common.Extensions;
using QueryAI.Application.Setup.Dtos;
using QueryAI.Application.Setup.Enums;
using QueryAI.Application.Setup.Requests;
using QueryAI.Application.Setup.Validations;
using QueryAI.Domain.Auditing.Enums;
using QueryAI.Domain.Common.Interfaces;
using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Users.Entities;
using QueryAI.Domain.Users.Errors;

namespace QueryAI.Application.Setup.Services;

public sealed class AccountSetupService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ISecurityAuditWriter audit,
    IClock clock)
{
    private static readonly CreateAccountRequestValidator CreateValidator = new();

    public async Task<SetupStatusDto> GetStatusAsync(CancellationToken cancellationToken) =>
        new(await users.AccountExistsAsync(cancellationToken));

    public async Task<Result<AuthenticatedSession>> CreateAccountAsync(
        CreateAccountRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await users.AccountExistsAsync(cancellationToken))
        {
            return await RejectAsync(cancellationToken);
        }

        if (await CreateValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var user = User.Create(request.Name, request.Email, passwordHasher.Hash(request.Password), clock.UtcNow);
        users.Add(user);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateKeyException)
        {
            users.Remove(user);
            return await RejectAsync(cancellationToken);
        }

        audit.Record(SecurityEventType.AccountCreated, user.Id, user.Id);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthenticatedSession(CurrentUserDto.From(user), user.SecurityStamp);
    }

    public async Task<AccountResetOutcome> ResetAsync(CancellationToken cancellationToken)
    {
        var account = await users.GetAccountAsync(cancellationToken);
        if (account is null)
        {
            return AccountResetOutcome.NoAccount;
        }

        users.Remove(account);
        audit.Record(SecurityEventType.AccountReset, actorUserId: null, targetUserId: null);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AccountResetOutcome.Removed;
    }

    private async Task<Result<AuthenticatedSession>> RejectAsync(CancellationToken cancellationToken)
    {
        audit.Record(SecurityEventType.AccountCreationRejected, actorUserId: null, targetUserId: null);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return UserErrors.AccountAlreadyExists;
    }
}
