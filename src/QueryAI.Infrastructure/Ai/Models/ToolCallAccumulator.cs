using System.Text;

namespace QueryAI.Infrastructure.Ai.Models;

internal sealed class ToolCallAccumulator
{
    public string? Id { get; set; }

    public StringBuilder Name { get; } = new();

    public StringBuilder Arguments { get; } = new();
}
