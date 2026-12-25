using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Employees;
using FluentValidation;

namespace EduQuest.Application.Features.Core.Employees.Commands;

public sealed record ResolveDuplicatePersonCommand(
    Guid EmployeeId,
    bool MergeIntoPrimary,
    Guid? PrimaryEmployeeId,
    string AuditReason,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<DuplicatePersonResolvedDto>
{
    public string CommandName => "Core.ResolveDuplicatePerson";
    public string? TargetEntityType => nameof(Employee);
    public string? TargetEntityId => EmployeeId.ToString();
}

public sealed record DuplicatePersonResolvedDto(
    Guid EmployeeId,
    string DuplicateReviewStatus,
    string EmploymentStatus,
    long RowVersion);

public sealed class ResolveDuplicatePersonValidator : AbstractValidator<ResolveDuplicatePersonCommand>
{
    public ResolveDuplicatePersonValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ResolveDuplicatePersonHandler(
    IEmployeeRepository employeeRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ResolveDuplicatePersonCommand, DuplicatePersonResolvedDto>
{
    public async Task<Result<DuplicatePersonResolvedDto>> HandleAsync(
        ResolveDuplicatePersonCommand command,
        CancellationToken ct)
    {
        var employee = await employeeRepository.GetByIdAsync(command.EmployeeId, ct);
        if (employee is null)
        {
            return Error.NotFound("EMPLOYEE_NOT_FOUND", "Employee was not found.");
        }

        if (employee.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Employee record changed. Reload and retry.");
        }

        if (command.MergeIntoPrimary && command.PrimaryEmployeeId.HasValue)
        {
            var primary = await employeeRepository.GetByIdAsync(command.PrimaryEmployeeId.Value, ct);
            if (primary is null)
            {
                return Error.NotFound("PRIMARY_EMPLOYEE_NOT_FOUND", "Primary employee record was not found.");
            }
        }

        employee.ResolveDuplicate(
            command.MergeIntoPrimary,
            command.PrimaryEmployeeId,
            command.AuditReason,
            timeProvider.GetUtcNow());

        return new DuplicatePersonResolvedDto(
            employee.Id,
            employee.DuplicateReviewStatus.ToString(),
            employee.Status.ToString(),
            employee.RowVersion + 1);
    }
}
