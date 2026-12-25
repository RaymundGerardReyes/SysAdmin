using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Employees;
using FluentValidation;

namespace EduQuest.Application.Features.Core.Employees.Commands;

public sealed record UpdateEmployeeStatusCommand(
    Guid EmployeeId,
    EmploymentStatus NewStatus,
    DateOnly? EndDate,
    string AuditReason,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<EmployeeStatusUpdatedDto>
{
    public string CommandName => "Core.UpdateEmployeeStatus";
    public string? TargetEntityType => nameof(Employee);
    public string? TargetEntityId => EmployeeId.ToString();
}

public sealed record EmployeeStatusUpdatedDto(Guid EmployeeId, string NewStatus, DateOnly? EndDate, long RowVersion);

public sealed class UpdateEmployeeStatusValidator : AbstractValidator<UpdateEmployeeStatusCommand>
{
    public UpdateEmployeeStatusValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateEmployeeStatusHandler(
    IEmployeeRepository employeeRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<UpdateEmployeeStatusCommand, EmployeeStatusUpdatedDto>
{
    public async Task<Result<EmployeeStatusUpdatedDto>> HandleAsync(
        UpdateEmployeeStatusCommand command,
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

        employee.UpdateStatus(command.NewStatus, command.EndDate, command.AuditReason, timeProvider.GetUtcNow());

        return new EmployeeStatusUpdatedDto(
            employee.Id,
            employee.Status.ToString(),
            employee.EndDate,
            employee.RowVersion + 1);
    }
}
