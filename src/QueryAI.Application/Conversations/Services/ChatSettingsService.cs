using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.Common.Extensions;
using QueryAI.Application.Conversations.Dtos;
using QueryAI.Application.Conversations.Requests;
using QueryAI.Application.Conversations.Validations;
using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Conversations.Entities;

namespace QueryAI.Application.Conversations.Services;

public sealed class ChatSettingsService(IChatSettingsRepository settings, IUnitOfWork unitOfWork)
{
    private static readonly SaveChatSettingsRequestValidator SaveValidator = new();

    public async Task<ChatSettingsDto> GetAsync(CancellationToken cancellationToken)
    {
        var saved = await settings.GetAsync(cancellationToken);
        return new ChatSettingsDto(saved?.ExplanationEnabled ?? true);
    }

    public async Task<Result> SaveAsync(SaveChatSettingsRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await SaveValidator.ValidateToErrorAsync(request, cancellationToken) is { } invalid)
        {
            return Result.Failure(invalid);
        }

        var saved = await settings.GetAsync(cancellationToken);
        if (saved is null)
        {
            saved = ChatSettings.CreateDefault();
            settings.Add(saved);
        }

        saved.SetExplanation(request.ExplanationEnabled!.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
