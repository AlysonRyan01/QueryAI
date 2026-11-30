using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Structures.Entities;

namespace QueryAI.Infrastructure.Persistence.Configurations;

internal sealed class DatabaseObjectConfiguration : IEntityTypeConfiguration<DatabaseObject>
{
    public void Configure(EntityTypeBuilder<DatabaseObject> builder)
    {
        builder.ToTable("database_objects");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.SchemaName).HasMaxLength(DatabaseObject.NameMaxLength).IsRequired();
        builder.Property(o => o.Name).HasMaxLength(DatabaseObject.NameMaxLength).IsRequired();
        builder.Property(o => o.Kind).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.HasIndex(o => new { o.ConnectionId, o.SchemaName, o.Name }).IsUnique();

        builder.HasOne<DatabaseConnection>()
            .WithMany()
            .HasForeignKey(o => o.ConnectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(o => o.Columns)
            .WithOne()
            .HasForeignKey(c => c.ObjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
