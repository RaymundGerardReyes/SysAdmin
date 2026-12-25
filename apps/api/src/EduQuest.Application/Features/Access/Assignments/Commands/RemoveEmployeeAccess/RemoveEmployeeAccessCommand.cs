using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Access.Assignments;
using FluentValidation;

namespace EduQuest.Application.Features.Access.Assignments.Commands.RemoveEmployeeAccess;

public sealed record RemoveEmployeeAccessCommand(
    Guid AssignmentId,
    string AuditReason,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<EmployeeAccessRemovedDto>
{
    public string CommandName => "Access.RemoveEmployeeAccess";
    public string? TargetEntityType => nameof(AccessAssignment);
    public string? TargetEntityId => AssignmentId.ToString();
}

public sealed record EmployeeAccessRemovedDto(
    Guid AssignmentId,
    Guid ServiceId,
    Guid ServiceAccountId,
    Guid EmployeeId,
    string Status,
    long RowVersion);

public sealed class RemoveEmployeeAccessValidator : AbstractValidator<RemoveEmployeeAccessCommand>
{
    public RemoveEmployeeAccessValidator()
    {
        RuleFor(x => x.AssignmentId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
