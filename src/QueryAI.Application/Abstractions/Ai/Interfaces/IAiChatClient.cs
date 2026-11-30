using QueryAI.Application.Abstractions.Ai.Models;

namespace QueryAI.Application.Abstractions.Ai.Interfaces;

public interface IAiChatClient
{
    bool IsConfigured { get; }

    bool AllowsDataCollection { get; }

    Task<AiCompletion> CompleteAsync(AiChatRequest request, CancellationToken cancellationToken);
}
