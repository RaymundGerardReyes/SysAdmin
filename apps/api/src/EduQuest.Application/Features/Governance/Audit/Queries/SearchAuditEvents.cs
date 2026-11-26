using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Governance.Audit;
using FluentValidation;

namespace EduQuest.Application.Features.Governance.Audit.Queries;

public sealed record SearchAuditEventsQuery(
    string? CommandName = null,
    string? ActorId = null,
    string? TargetEntityType = null,
    string? TargetEntityId = null,
    AuditResultStatus? ResultStatus = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    string? Cursor = null,
    int Limit = 25)
    : IQuery<CursorPage<AuditEventSummaryDto>>
{
    public string QueryName => "Governance.SearchAuditEvents";
}

public sealed class SearchAuditEventsValidator : AbstractValidator<SearchAuditEventsQuery>
{
    public SearchAuditEventsValidator()
    {
        RuleFor(x => x.Limit).InclusiveBetween(1, 100);
        RuleFor(x => x.ToUtc)
            .GreaterThanOrEqualTo(x => x.FromUtc!.Value)
            .When(x => x.FromUtc.HasValue && x.ToUtc.HasValue);
    }
}

public sealed class SearchAuditEventsHandler(IAuditRepository auditRepository)
    : IQueryHandler<SearchAuditEventsQuery, CursorPage<AuditEventSummaryDto>>
{
    public async Task<Result<CursorPage<AuditEventSummaryDto>>> HandleAsync(
        SearchAuditEventsQuery query,
        CancellationToken ct)
    {
        var page = await auditRepository.SearchAsync(
            new AuditEventSearchFilter(
                query.CommandName,
                query.ActorId,
                query.TargetEntityType,
                query.TargetEntityId,
                query.ResultStatus,
                query.FromUtc,
                query.ToUtc,
                query.Cursor,
                query.Limit),
            ct);

        return Result<CursorPage<AuditEventSummaryDto>>.Success(page);
    }
}
