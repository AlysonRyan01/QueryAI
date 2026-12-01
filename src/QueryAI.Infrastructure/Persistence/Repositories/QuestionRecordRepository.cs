using Microsoft.EntityFrameworkCore;
using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Questions.Entities;
using QueryAI.Domain.Questions.Models;
using QueryAI.Infrastructure.Persistence.Contexts;

namespace QueryAI.Infrastructure.Persistence.Repositories;

internal sealed class QuestionRecordRepository(AppDbContext db) : IQuestionRecordRepository
{
    public void Add(QuestionRecord record) => db.QuestionRecords.Add(record);

    public Task<QuestionRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.QuestionRecords.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<QuestionRecord?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        db.QuestionRecords.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<int> CountCalledSinceAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        CalledSince(since).CountAsync(cancellationToken);

    public Task<DateTimeOffset?> FirstCalledSinceAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        CalledSince(since).MinAsync(r => (DateTimeOffset?)r.CreatedAtUtc, cancellationToken);

    public async Task<UsageTotals> SumUsageSinceAsync(DateTimeOffset since, CancellationToken cancellationToken)
    {
        var totals = await CalledSince(since)
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Questions = group.Count(),
                InputTokens = group.Sum(r => (long)r.InputTokens),
                OutputTokens = group.Sum(r => (long)r.OutputTokens),
                Cost = group.Sum(r => r.Cost),
            })
            .FirstOrDefaultAsync(cancellationToken);

        return totals is null
            ? new UsageTotals(0, 0, 0, 0m)
            : new UsageTotals(totals.Questions, totals.InputTokens, totals.OutputTokens, totals.Cost);
    }

    private IQueryable<QuestionRecord> CalledSince(DateTimeOffset since) =>
        db.QuestionRecords.AsNoTracking().Where(r => r.CalledProvider && r.CreatedAtUtc >= since);
}
