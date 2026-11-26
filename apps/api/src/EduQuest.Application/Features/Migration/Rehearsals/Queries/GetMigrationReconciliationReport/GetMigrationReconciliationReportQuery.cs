using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Migration.Rehearsals;

namespace EduQuest.Application.Features.Migration.Rehearsals.Queries.GetMigrationReconciliationReport;

public sealed record GetMigrationReconciliationReportQuery(Guid? RunId = null, int Limit = 20)
    : IQuery<IReadOnlyList<MigrationReconciliationScorecardDto>>
{
    public string QueryName => "Migration.GetMigrationReconciliationReport";
    public string? TargetEntityType => nameof(MigrationRun);
    public string? TargetEntityId => RunId?.ToString();
}
