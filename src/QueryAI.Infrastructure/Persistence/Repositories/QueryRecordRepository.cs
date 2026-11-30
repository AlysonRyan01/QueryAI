using QueryAI.Application.Abstractions.Persistence.Interfaces;
using QueryAI.Domain.Querying.Entities;
using QueryAI.Infrastructure.Persistence.Contexts;

namespace QueryAI.Infrastructure.Persistence.Repositories;

internal sealed class QueryRecordRepository(AppDbContext db) : IQueryRecordRepository
{
    public void Add(QueryRecord record) => db.QueryRecords.Add(record);
}
