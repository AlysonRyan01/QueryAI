using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QueryAI.Domain.Querying.Entities;

namespace QueryAI.Infrastructure.Persistence.Configurations;

internal sealed class QueryRecordConfiguration : IEntityTypeConfiguration<QueryRecord>
{
    public void Configure(EntityTypeBuilder<QueryRecord> builder)
    {
        builder.ToTable("query_records");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.ConnectionName).HasMaxLength(QueryRecord.ConnectionNameMaxLength).IsRequired();
        builder.Property(r => r.Statement).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(r => r.RejectionCode).HasConversion<string>().HasMaxLength(40);
        builder.HasIndex(r => r.CreatedAtUtc);
    }
}
