using QueryAI.Domain.Common.Interfaces;

namespace QueryAI.Infrastructure.Tests.Ai;

internal sealed class ManualClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
}
