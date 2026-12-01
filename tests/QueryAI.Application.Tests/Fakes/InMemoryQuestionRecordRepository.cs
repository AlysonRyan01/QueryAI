using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Questions.Entities;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class InMemoryQuestionRecordRepository : IQuestionRecordRepository
{
    public List<QuestionRecord> Records { get; } = [];

    public void Add(QuestionRecord record) => Records.Add(record);

    public Task<QuestionRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Records.FirstOrDefault(r => r.Id == id));

    public Task<QuestionRecord?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        GetByIdAsync(id, cancellationToken);

    public Task<int> CountCalledSinceAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult(CalledSince(since).Count());

    public Task<DateTimeOffset?> FirstCalledSinceAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult(CalledSince(since).Min(r => (DateTimeOffset?)r.CreatedAtUtc));

    public Task<UsageTotals> SumUsageSinceAsync(DateTimeOffset since, CancellationToken cancellationToken)
    {
        var called = CalledSince(since).ToList();
        return Task.FromResult(new UsageTotals(
            called.Count,
            called.Sum(r => (long)r.InputTokens),
            called.Sum(r => (long)r.OutputTokens),
            called.Sum(r => r.Cost)));
    }

    private IEnumerable<QuestionRecord> CalledSince(DateTimeOffset since) =>
        Records.Where(r => r.CalledProvider && r.CreatedAtUtc >= since);
}
