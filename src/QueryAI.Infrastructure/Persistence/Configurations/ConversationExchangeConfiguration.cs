using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QueryAI.Domain.Conversations.Entities;
using QueryAI.Domain.Questions.Entities;

namespace QueryAI.Infrastructure.Persistence.Configurations;

internal sealed class ConversationExchangeConfiguration : IEntityTypeConfiguration<ConversationExchange>
{
    public void Configure(EntityTypeBuilder<ConversationExchange> builder)
    {
        builder.ToTable("conversation_exchanges");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Question).IsRequired();
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(e => e.ExplanationStatus).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(e => e.ModelId).HasMaxLength(QuestionRecord.ModelIdMaxLength);
        builder.Property(e => e.Cost).HasPrecision(20, 10);
        builder.HasOne<Conversation>()
            .WithMany()
            .HasForeignKey(e => e.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
