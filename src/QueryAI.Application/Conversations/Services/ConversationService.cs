using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.Conversations.Dtos;
using QueryAI.Domain.Common.Results;
using QueryAI.Domain.Conversations.Errors;

namespace QueryAI.Application.Conversations.Services;

public sealed class ConversationService(
    IConversationRepository conversations,
    IDatabaseConnectionRepository connections,
    IUnitOfWork unitOfWork)
{
    public const int MaxListed = 200;

    public async Task<IReadOnlyList<ConversationSummaryDto>> ListAsync(CancellationToken cancellationToken)
    {
        var recent = await conversations.ListRecentAsync(MaxListed, cancellationToken);
        var names = (await connections.ListAsync(cancellationToken)).ToDictionary(c => c.Id, c => c.Name);

        return recent
            .Select(c => new ConversationSummaryDto(
                c.Id,
                c.Title,
                c.ConnectionId,
                names.GetValueOrDefault(c.ConnectionId, c.ConnectionName),
                names.ContainsKey(c.ConnectionId),
                c.UpdatedAtUtc))
            .ToList();
    }

    public async Task<Result<ConversationDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var conversation = await conversations.GetByIdAsync(id, cancellationToken);
        if (conversation is null)
        {
            return ConversationErrors.NotFound;
        }

        var connection = await connections.GetByIdAsync(conversation.ConnectionId, cancellationToken);
        var exchanges = await conversations.ListExchangesAsync(id, cancellationToken);

        return new ConversationDto(
            conversation.Id,
            conversation.Title,
            conversation.ConnectionId,
            connection?.Name ?? conversation.ConnectionName,
            connection is not null,
            exchanges.Select(ExchangeDto.From).ToList(),
            exchanges.Sum(e => e.InputTokens),
            exchanges.Sum(e => e.OutputTokens),
            exchanges.Sum(e => e.Cost));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var conversation = await conversations.GetByIdAsync(id, cancellationToken);
        if (conversation is null)
        {
            return Result.Failure(ConversationErrors.NotFound);
        }

        conversations.Remove(conversation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
