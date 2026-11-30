using QueryAI.Domain.Connections.Enums;

namespace QueryAI.Application.Abstractions.Databases.Interfaces;

public interface ISqlPromptRules
{
    DatabaseKind Kind { get; }

    string Text { get; }
}
