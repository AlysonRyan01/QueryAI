using QueryAI.Application.Querying.Dtos;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Conversations.Entities;

namespace QueryAI.Application.Conversations.Models;

public sealed class ChatTurn(
    DatabaseConnection connection, Conversation conversation, ConversationExchange exchange, Guid? modelId)
{
    public DatabaseConnection Connection { get; } = connection;

    public Conversation Conversation { get; } = conversation;

    public ConversationExchange Exchange { get; } = exchange;

    public Guid? ModelId { get; } = modelId;

    public Guid? QuestionRecordId { get; set; }

    public ExecutionResultDto? Execution { get; set; }

    public bool Failed { get; set; }
}
