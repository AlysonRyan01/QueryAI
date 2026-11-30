using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QueryAI.Domain.AiModels.Entities;

namespace QueryAI.Infrastructure.Persistence.Configurations;

internal sealed class AiModelConfiguration : IEntityTypeConfiguration<AiModel>
{
    public void Configure(EntityTypeBuilder<AiModel> builder)
    {
        builder.ToTable("ai_models");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.ModelId).HasMaxLength(AiModel.ModelIdMaxLength).IsRequired();
        builder.Property(m => m.Name).HasMaxLength(AiModel.NameMaxLength).IsRequired();
        builder.HasIndex(m => m.ModelId).IsUnique();
        builder.HasIndex(m => m.IsDefault).IsUnique().HasFilter("is_default");
    }
}
