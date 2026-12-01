using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.Questions.Models;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Conversations.Enums;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Application.Conversations.Services;

public sealed class ConversationContext(
    IConversationRepository conversations,
    IDatabaseStructureRepository structures,
    IEnumerable<ISqlValidator> validators)
{
    public const int MaxExchanges = 10;
    public const int MaxCharacters = 10_000;

    public async Task<IReadOnlyList<PreviousExchange>> BuildAsync(
        DatabaseConnection connection,
        Guid conversationId,
        Guid currentExchangeId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var validator = validators.FirstOrDefault(v => v.Kind == connection.Kind);
        if (validator is null || ExecutionScope.CheckStructure(connection) is not null)
        {
            return [];
        }

        var exchanges = await conversations.ListExchangesAsync(conversationId, cancellationToken);
        var candidates = exchanges
            .Where(e => e.Id != currentExchangeId && e.Status == ExchangeStatus.Completed && e.Sql is not null)
            .Reverse()
            .ToList();
        if (candidates.Count == 0)
        {
            return [];
        }

        var scope = ExecutionScope.From(await structures.ListAsync(connection.Id, cancellationToken));
        var history = new List<PreviousExchange>();
        var characters = 0;
        foreach (var exchange in candidates)
        {
            if (validator.Validate(exchange.Sql!, scope).Accepted is null)
            {
                continue;
            }

            characters += exchange.Question.Length + exchange.Sql!.Length;
            if (characters > MaxCharacters)
            {
                break;
            }

            history.Add(new PreviousExchange(exchange.Question, exchange.Sql));
            if (history.Count == MaxExchanges)
            {
                break;
            }
        }

        history.Reverse();
        return history;
    }
}
