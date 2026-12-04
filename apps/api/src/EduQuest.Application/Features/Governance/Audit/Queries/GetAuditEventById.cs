using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Governance.Audit.Queries;

public sealed record GetAuditEventByIdQuery(Guid AuditEventId)
    : IQuery<AuditEventDetailDto>
{
    public string QueryName => "Governance.GetAuditEventById";
    public string? TargetEntityType => "AuditEvent";
    public string? TargetEntityId => AuditEventId.ToString("D");
}

public sealed class GetAuditEventByIdValidator : AbstractValidator<GetAuditEventByIdQuery>
{
    public GetAuditEventByIdValidator()
    {
        RuleFor(x => x.AuditEventId).NotEmpty();
    }
}

public sealed class GetAuditEventByIdHandler(IAuditRepository auditRepository)
    : IQueryHandler<GetAuditEventByIdQuery, AuditEventDetailDto>
{
    public async Task<Result<AuditEventDetailDto>> HandleAsync(
        GetAuditEventByIdQuery query,
        CancellationToken ct)
    {
        var detail = await auditRepository.GetByIdWithChangesAsync(query.AuditEventId, ct);
        return detail is null
            ? Error.NotFound("AUDIT_EVENT_NOT_FOUND", "The requested audit event was not found.")
            : Result<AuditEventDetailDto>.Success(detail);
    }
}
