using EduQuest.Domain.Reporting.CrmDistribution;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Context;

public sealed partial class EduQuestDbContext
{
    public DbSet<CrmAutoSendSchedule> CrmAutoSendSchedules => Set<CrmAutoSendSchedule>();
    public DbSet<CrmReportDelivery> CrmReportDeliveries => Set<CrmReportDelivery>();
    public DbSet<CrmReportViewerGrant> CrmReportViewerGrants => Set<CrmReportViewerGrant>();
}
