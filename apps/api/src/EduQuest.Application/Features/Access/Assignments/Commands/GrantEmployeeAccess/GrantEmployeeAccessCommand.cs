using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Access.Assignments;
using FluentValidation;

namespace EduQuest.Application.Features.Access.Assignments.Commands.GrantEmployeeAccess;

public sealed record GrantEmployeeAccessCommand(
    Guid ServiceAccountId,
    Guid EmployeeId,
    string AccessRole,
    string IdempotencyKey)
    : IControlledCommand<EmployeeAccessGrantedDto>
{
    public string CommandName => "Access.GrantEmployeeAccess";
    public string? TargetEntityType => nameof(AccessAssignment);
}

public sealed record EmployeeAccessGrantedDto(
    Guid AssignmentId,
    Guid ServiceId,
    Guid ServiceAccountId,
    Guid EmployeeId,
    string AccessRole,
    string Status,
    long RowVersion);

public sealed class GrantEmployeeAccessValidator : AbstractValidator<GrantEmployeeAccessCommand>
{
    public GrantEmployeeAccessValidator()
    {
        RuleFor(x => x.ServiceAccountId).NotEmpty();
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.AccessRole).NotEmpty().MaximumLength(100);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
