using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Application.AiModels.Dtos;
using QueryAI.Domain.Common.Interfaces;

namespace QueryAI.Application.AiModels.Services;

public sealed class AiUsageService(IQuestionRecordRepository records, IClock clock)
{
    public async Task<AiUsageDto> GetAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow.UtcDateTime;
        var today = new DateTimeOffset(now.Date, TimeSpan.Zero);
        var month = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);

        var todayTotals = await records.SumUsageSinceAsync(today, cancellationToken);
        var monthTotals = await records.SumUsageSinceAsync(month, cancellationToken);

        return new AiUsageDto(UsageTotalsDto.From(todayTotals), UsageTotalsDto.From(monthTotals));
    }
}
