using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Migration.Rehearsals.Queries.GetMigrationReconciliationReport;

public sealed class GetMigrationReconciliationReportHandler(IMigrationRepository migrationRepository)
    : IQueryHandler<GetMigrationReconciliationReportQuery, IReadOnlyList<MigrationReconciliationScorecardDto>>
{
    public async Task<Result<IReadOnlyList<MigrationReconciliationScorecardDto>>> HandleAsync(
        GetMigrationReconciliationReportQuery query,
        CancellationToken ct)
    {
        if (query.RunId.HasValue)
        {
            var single = await migrationRepository.GetScorecardByIdAsync(query.RunId.Value, ct);
            return single is null
                ? Error.NotFound("MIGRATION_RUN_NOT_FOUND", "Migration rehearsal run was not found.")
                : Result<IReadOnlyList<MigrationReconciliationScorecardDto>>.Success([single]);
        }

        var items = await migrationRepository.ListRecentScorecardsAsync(Math.Clamp(query.Limit, 1, 100), ct);
        return Result<IReadOnlyList<MigrationReconciliationScorecardDto>>.Success(items);
    }
}
