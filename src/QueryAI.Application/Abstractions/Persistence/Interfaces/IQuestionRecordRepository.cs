using QueryAI.Domain.Questions.Entities;
using QueryAI.Domain.Questions.Models;

namespace QueryAI.Application.Abstractions.Persistence.Interfaces;

public interface IQuestionRecordRepository
{
    void Add(QuestionRecord record);

    Task<QuestionRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<QuestionRecord?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task<int> CountCalledSinceAsync(DateTimeOffset since, CancellationToken cancellationToken);

    Task<DateTimeOffset?> FirstCalledSinceAsync(DateTimeOffset since, CancellationToken cancellationToken);

    Task<UsageTotals> SumUsageSinceAsync(DateTimeOffset since, CancellationToken cancellationToken);
}
