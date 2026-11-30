using QueryAI.Application.Abstractions.Databases.Interfaces;
using QueryAI.Domain.Connections.Enums;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class FakeSqlPromptRules : ISqlPromptRules
{
    public DatabaseKind Kind => DatabaseKind.PostgreSql;

    public string Text => "REGRAS-DO-DIALETO";
}
