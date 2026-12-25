using EduQuest.Domain.Governance.Audit;
using EduQuest.Domain.Governance.SafeRestore;
using EduQuest.Domain.Governance.SectionVisibility;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Context;

public sealed partial class EduQuestDbContext
{
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<AuditChange> AuditChanges => Set<AuditChange>();
    public DbSet<RecordVersion> RecordVersions => Set<RecordVersion>();
    public DbSet<DocumentSectionVisibility> DocumentSectionVisibilities => Set<DocumentSectionVisibility>();
}
