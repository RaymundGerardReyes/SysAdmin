using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Governance.SafeRestore.Queries;

public sealed record RecordVersionSummaryDto(
    Guid Id,
    string EntityType,
    string EntityId,
    int VersionNumber,
    long EntityRowVersion,
    Guid SourceAuditEventId,
    string CapturedByActorId,
    DateTimeOffset CapturedAtUtc);

public sealed record ListRecordVersionsQuery(
    string EntityType,
    string EntityId,
    int Limit = 25)
    : IQuery<IReadOnlyList<RecordVersionSummaryDto>>
{
    public string QueryName => "Governance.ListRecordVersions";
    public string? TargetEntityType => EntityType;
    public string? TargetEntityId => EntityId;
}

public sealed class ListRecordVersionsValidator : AbstractValidator<ListRecordVersionsQuery>
{
    public ListRecordVersionsValidator()
    {
        RuleFor(x => x.EntityType).NotEmpty().MaximumLength(128);
        RuleFor(x => x.EntityId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Limit).InclusiveBetween(1, 100);
    }
}

public sealed class ListRecordVersionsHandler(IRecordVersionRepository versionRepository)
    : IQueryHandler<ListRecordVersionsQuery, IReadOnlyList<RecordVersionSummaryDto>>
{
    public async Task<Result<IReadOnlyList<RecordVersionSummaryDto>>> HandleAsync(
        ListRecordVersionsQuery query,
        CancellationToken ct)
    {
        var rows = await versionRepository.ListByEntityAsync(
            query.EntityType.Trim(),
            query.EntityId.Trim(),
            query.Limit,
            ct);

        IReadOnlyList<RecordVersionSummaryDto> dtos = rows
            .Select(v => new RecordVersionSummaryDto(
                v.Id,
                v.EntityType,
                v.EntityId,
                v.VersionNumber,
                v.EntityRowVersion,
                v.SourceAuditEventId,
                v.CapturedByActorId,
                v.CapturedAtUtc))
            .ToArray();

        return Result<IReadOnlyList<RecordVersionSummaryDto>>.Success(dtos);
    }
}
