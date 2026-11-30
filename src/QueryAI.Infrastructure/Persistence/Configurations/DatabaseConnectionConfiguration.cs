using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QueryAI.Domain.Connections.Entities;

namespace QueryAI.Infrastructure.Persistence.Configurations;

internal sealed class DatabaseConnectionConfiguration : IEntityTypeConfiguration<DatabaseConnection>
{
    public void Configure(EntityTypeBuilder<DatabaseConnection> builder)
    {
        builder.ToTable("database_connections");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Name).HasMaxLength(DatabaseConnection.NameMaxLength).IsRequired();
        builder.Property(c => c.NormalizedName).HasMaxLength(DatabaseConnection.NameMaxLength).IsRequired();
        builder.HasIndex(c => c.NormalizedName).IsUnique();

        builder.Property(c => c.Description).HasMaxLength(DatabaseConnection.DescriptionMaxLength);
        builder.Property(c => c.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.Host).HasMaxLength(DatabaseConnection.HostMaxLength).IsRequired();
        builder.Property(c => c.DatabaseName).HasMaxLength(DatabaseConnection.DatabaseNameMaxLength).IsRequired();
        builder.Property(c => c.Username).HasMaxLength(DatabaseConnection.UsernameMaxLength).IsRequired();
        builder.Property(c => c.PasswordCiphertext).IsRequired();

        builder.Property(c => c.StructureOutdated).HasDefaultValue(false).ValueGeneratedNever();

        builder.Ignore(c => c.Access);
    }
}
