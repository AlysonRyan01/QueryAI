using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QueryAI.Domain.Structures.Entities;

namespace QueryAI.Infrastructure.Persistence.Configurations;

internal sealed class DatabaseColumnConfiguration : IEntityTypeConfiguration<DatabaseColumn>
{
    public void Configure(EntityTypeBuilder<DatabaseColumn> builder)
    {
        builder.ToTable("database_columns");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Name).HasMaxLength(DatabaseColumn.NameMaxLength).IsRequired();
        builder.Property(c => c.DataType).IsRequired();
        builder.HasIndex(c => new { c.ObjectId, c.Name }).IsUnique();
    }
}
