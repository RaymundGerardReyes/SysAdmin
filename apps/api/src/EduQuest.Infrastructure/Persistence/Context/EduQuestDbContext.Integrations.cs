using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Domain.Integrations.ZohoBigin;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Context;

public sealed partial class EduQuestDbContext
{
    public DbSet<GoogleChatConnection> GoogleChatConnections => Set<GoogleChatConnection>();
    public DbSet<ZohoBiginConnection> ZohoBiginConnections => Set<ZohoBiginConnection>();
    public DbSet<ZohoBiginParentCacheRecord> ZohoBiginParentCacheRecords => Set<ZohoBiginParentCacheRecord>();
    public DbSet<ZohoBiginActivitySnapshot> ZohoBiginActivitySnapshots => Set<ZohoBiginActivitySnapshot>();
    public DbSet<ZohoBiginAuditEvent> ZohoBiginAuditEvents => Set<ZohoBiginAuditEvent>();
}
