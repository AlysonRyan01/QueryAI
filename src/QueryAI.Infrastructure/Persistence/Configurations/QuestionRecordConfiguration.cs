using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QueryAI.Domain.Querying.Entities;
using QueryAI.Domain.Questions.Entities;

namespace QueryAI.Infrastructure.Persistence.Configurations;

internal sealed class QuestionRecordConfiguration : IEntityTypeConfiguration<QuestionRecord>
{
    public void Configure(EntityTypeBuilder<QuestionRecord> builder)
    {
        builder.ToTable("question_records");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.ConnectionName).HasMaxLength(QueryRecord.ConnectionNameMaxLength).IsRequired();
        builder.Property(r => r.Question).IsRequired();
        builder.Property(r => r.ModelId).HasMaxLength(QuestionRecord.ModelIdMaxLength);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(r => r.FailureCode).HasConversion<string>().HasMaxLength(40);
        builder.Property(r => r.Cost).HasPrecision(20, 10);
        builder.HasIndex(r => r.CreatedAtUtc);
    }
}
