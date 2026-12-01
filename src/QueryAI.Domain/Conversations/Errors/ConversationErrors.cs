using QueryAI.Domain.Common.Errors;

namespace QueryAI.Domain.Conversations.Errors;

public static class ConversationErrors
{
    public static readonly Error NotFound = Error.NotFound("conversation_not_found", "Conversa não encontrada.");
}
