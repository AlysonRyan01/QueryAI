using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Querying.Entities;

namespace QueryAI.Application.Tests.Fakes;

internal sealed class InMemoryQueryRecordRepository : IQueryRecordRepository
{
    public List<QueryRecord> Records { get; } = [];

    public void Add(QueryRecord record) => Records.Add(record);
}
