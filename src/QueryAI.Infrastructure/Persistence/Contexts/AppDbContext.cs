using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QueryAI.Domain.AiModels.Entities;
using QueryAI.Domain.Auditing.Entities;
using QueryAI.Domain.Connections.Entities;
using QueryAI.Domain.Conversations.Entities;
using QueryAI.Domain.Querying.Entities;
using QueryAI.Domain.Questions.Entities;
using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Users.Entities;

namespace QueryAI.Infrastructure.Persistence.Contexts;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<User> Users => Set<User>();

    public DbSet<SecurityAuditEvent> SecurityAuditEvents => Set<SecurityAuditEvent>();

    public DbSet<DatabaseConnection> DatabaseConnections => Set<DatabaseConnection>();

    public DbSet<DatabaseObject> DatabaseObjects => Set<DatabaseObject>();

    public DbSet<QueryRecord> QueryRecords => Set<QueryRecord>();

    public DbSet<AiModel> AiModels => Set<AiModel>();

    public DbSet<QuestionRecord> QuestionRecords => Set<QuestionRecord>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<ConversationExchange> ConversationExchanges => Set<ConversationExchange>();

    public DbSet<ChatSettings> ChatSettings => Set<ChatSettings>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
