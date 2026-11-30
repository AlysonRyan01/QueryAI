using QueryAI.Domain.Querying.Entities;

namespace QueryAI.Application.Abstractions.Persistence.Interfaces;

public interface IQueryRecordRepository
{
    void Add(QueryRecord record);
}
